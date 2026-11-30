import { useCallback, useEffect, useState } from 'react'

import donationService from '../services/donationService'
import { useNotifications } from '../../notifications/context/NotificationContext'

const getDonationStatus = (status) => {
    const normalized = String(status || '').toLowerCase()

    if (normalized === 'pendingrequesterconfirmation') {
        return 'Awaiting your confirmation'
    }

    if (normalized === 'confirmed') {
        return 'Confirmed'
    }

    if (normalized === 'disputed') {
        return 'Disputed'
    }

    if (normalized === 'cancelled' || normalized === '4') {
        return 'Cancelled due to request closure'
    }

    return status || 'Unknown'
}

const getDonationStatusClass = (status) => {
    const normalized = String(status || '').toLowerCase()

    if (normalized === 'pendingrequesterconfirmation') {
        return 'bg-warning text-dark'
    }

    if (normalized === 'confirmed') {
        return 'bg-success'
    }

    if (normalized === 'disputed') {
        return 'bg-danger'
    }

    if (normalized === 'cancelled' || normalized === '4') {
        return 'bg-secondary'
    }

    return 'bg-secondary'
}

const unwrapList = (result) => {
    if (Array.isArray(result)) {
        return result
    }

    return result?.items ?? result?.data ?? []
}

const getErrorMessage = (error) =>
    error?.message ||
    error?.data?.message ||
    'Something went wrong. Please try again.'

function RequesterDonationConfirmations({ bloodRequests = [] }) {
    const [donationsByRequest, setDonationsByRequest] = useState({})
    const [loadingRequestId, setLoadingRequestId] = useState(null)
    const [processingDonationId, setProcessingDonationId] = useState(null)

    const [error, setError] = useState('')
    const [actionError, setActionError] = useState('')
    const [actionMessage, setActionMessage] = useState('')

    const { donationVersion } = useNotifications()

    const loadDonations = useCallback(async (requestId) => {
        setLoadingRequestId(requestId)
        setError('')

        try {
            const result =
                await donationService.getDonationsForRequest(requestId)

            const items = unwrapList(result)

            setDonationsByRequest(previous => ({
                ...previous,
                [requestId]: items,
            }))
        } catch (err) {
            setError(getErrorMessage(err))
        } finally {
            setLoadingRequestId(null)
        }
    }, [])

    const loadAllDonations = useCallback(async () => {
        if (bloodRequests.length === 0) {
            setDonationsByRequest({})
            return
        }

        setError('')

        try {
            const results = await Promise.all(
                bloodRequests.map(async request => {
                    const requestId = request.id

                    const result =
                        await donationService.getDonationsForRequest(
                            requestId
                        )

                    return {
                        requestId,
                        donations: unwrapList(result),
                    }
                })
            )

            const nextState = {}

            results.forEach(result => {
                nextState[result.requestId] = result.donations
            })

            setDonationsByRequest(nextState)
        } catch (err) {
            setError(getErrorMessage(err))
        }
    }, [bloodRequests])

    useEffect(() => {
        loadAllDonations()
    }, [loadAllDonations, donationVersion])

    const handleDonationAction = async (donation, action) => {
        const donationId = donation.id

        const isConfirm = action === 'confirm'

        const message = isConfirm
            ? 'Confirm that this donor completed the blood donation?'
            : 'Are you sure you want to dispute this donation confirmation?'

        if (!window.confirm(message)) {
            return
        }

        setProcessingDonationId(donationId)
        setActionError('')
        setActionMessage('')

        try {
            if (isConfirm) {
                await donationService.confirmDonationByRequester(
                    donationId
                )
            } else {
                await donationService.disputeDonation(donationId)
            }

            setActionMessage(
                isConfirm
                    ? 'Donation confirmed successfully.'
                    : 'Donation confirmation disputed successfully.'
            )

            await loadDonations(donation.bloodRequestId)
        } catch (err) {
            setActionError(getErrorMessage(err))
        } finally {
            setProcessingDonationId(null)
        }
    }

    if (bloodRequests.length === 0) {
        return null
    }

    return (
        <section className="container pb-5">
            <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
                <div>
                    <h3 className="fw-bold mb-1">
                        Donation Verification
                    </h3>

                    <p className="text-muted mb-0">
                        Verify donations reported by donors and track
                        request fulfillment.
                    </p>
                </div>

                <button
                    type="button"
                    className="btn btn-outline-primary btn-sm"
                    onClick={loadAllDonations}
                    disabled={loadingRequestId !== null}
                >
                    Refresh All
                </button>
            </div>

            {actionMessage && (
                <div className="alert alert-success" role="alert">
                    {actionMessage}
                </div>
            )}

            {actionError && (
                <div className="alert alert-danger" role="alert">
                    {actionError}
                </div>
            )}

            {error && (
                <div className="alert alert-danger" role="alert">
                    {error}
                </div>
            )}

            <div className="row g-3">
                {bloodRequests.map(request => {
                    const requestId = request.id
                    const donations =
                        donationsByRequest[requestId] || []

                    const confirmedUnits = donations.filter(
                        donation =>
                            String(donation.status).toLowerCase() ===
                            'confirmed'
                    ).length

                    const unitsRequired = Number(
                        request.unitsRequired ??
                        donations[0]?.unitsRequired ??
                        0
                    )

                    const progressPercentage = unitsRequired > 0
                        ? Math.min(
                            100,
                            (confirmedUnits / unitsRequired) * 100
                        )
                        : 0

                    const pendingDonations = donations.filter(
                        donation =>
                            String(donation.status).toLowerCase() ===
                            'pendingrequesterconfirmation'
                    )

                    const cancelledDonations = donations.filter(
                        donation =>
                            String(donation.status).toLowerCase() === 'cancelled'
                    )

                    const isLoading =
                        loadingRequestId === requestId

                    return (
                        <div
                            className="col-12"
                            key={requestId}
                        >
                            <div className="card border-0 shadow-sm">
                                <div className="card-body">
                                    <div className="d-flex flex-wrap justify-content-between align-items-start gap-2">
                                        <div>
                                            <h5 className="fw-bold mb-1">
                                                {request.hospitalName ||
                                                    `Blood Request #${requestId}`}
                                            </h5>

                                            <p className="text-muted small mb-2">
                                                {request.hospitalAddress}
                                            </p>
                                        </div>

                                        <span className="badge bg-primary">
                                            {request.bloodGroup || 'Blood'}
                                        </span>
                                    </div>

                                    <div className="row g-3 mb-3">
                                        <div className="col-6 col-md-4">
                                            <small className="text-muted">
                                                Confirmed units
                                            </small>

                                            <div className="fs-5 fw-bold text-success">
                                                {confirmedUnits}
                                            </div>
                                        </div>

                                        <div className="col-6 col-md-4">
                                            <small className="text-muted">
                                                Units required
                                            </small>

                                            <div className="fs-5 fw-bold">
                                                {unitsRequired || '--'}
                                            </div>
                                        </div>

                                        <div className="col-12 col-md-4">
                                            <small className="text-muted">
                                                Request status
                                            </small>

                                            <div className="fw-bold">
                                                {request.status || '--'}
                                            </div>
                                            {String(request.status).toLowerCase() === 'cancelled' && (
                                                <div className="alert alert-secondary mt-3 mb-3">
                                                    <strong>Blood request cancelled.</strong>
                                                    <p className="mb-0 mt-1">
                                                        Pending donation confirmations associated with this
                                                        request have been cancelled. Confirmed donation history
                                                        has been preserved.
                                                    </p>
                                                </div>
                                            )}
                                        </div>
                                    </div>

                                    {unitsRequired > 0 && (
                                        <div className="mb-3">
                                            <div className="d-flex justify-content-between small mb-1">
                                                <span>
                                                    Fulfillment progress
                                                </span>

                                                <strong>
                                                    {confirmedUnits} / {unitsRequired}
                                                </strong>
                                            </div>

                                            <div
                                                className="progress"
                                                role="progressbar"
                                                aria-valuenow={progressPercentage}
                                                aria-valuemin="0"
                                                aria-valuemax="100"
                                                style={{ height: '10px' }}
                                            >
                                                <div
                                                    className="progress-bar bg-success"
                                                    style={{
                                                        width: `${progressPercentage}%`,
                                                    }}
                                                />
                                            </div>
                                        </div>
                                    )}

                                    <hr />

                                    <div className="d-flex justify-content-between align-items-center flex-wrap gap-2 mb-3">
                                        <h6 className="fw-bold mb-0">
                                            Donor Confirmations
                                        </h6>

                                        <button
                                            type="button"
                                            className="btn btn-sm btn-outline-secondary"
                                            onClick={() =>
                                                loadDonations(requestId)
                                            }
                                            disabled={isLoading}
                                        >
                                            {isLoading
                                                ? 'Refreshing...'
                                                : 'Refresh'}
                                        </button>
                                    </div>

                                    {isLoading ? (
                                        <div className="alert alert-info mb-0">
                                            Loading donation confirmations...
                                        </div>
                                    ) : donations.length === 0 ? (
                                        <div className="alert alert-light border mb-0">
                                            No donors have confirmed a
                                            completed donation for this request.
                                        </div>
                                    ) : (
                                        <div className="table-responsive">
                                            <table className="table table-hover align-middle mb-0">
                                                <thead>
                                                    <tr>
                                                        <th>Donation ID</th>
                                                        <th>Donor Profile</th>
                                                        <th>Donor confirmed at</th>
                                                        <th>Status</th>
                                                        <th>Action</th>
                                                    </tr>
                                                </thead>

                                                <tbody>
                                                    {donations.map(donation => {
                                                        const isPending =
                                                            String(
                                                                donation.status
                                                            ).toLowerCase() ===
                                                            'pendingrequesterconfirmation'

                                                        const isProcessing =
                                                            processingDonationId ===
                                                            donation.id

                                                        return (
                                                            <tr key={donation.id}>
                                                                <td>
                                                                    #{donation.id}
                                                                </td>

                                                                <td>
                                                                    #{donation.donorProfileId}
                                                                </td>

                                                                <td>
                                                                    {donation.donorConfirmedAt
                                                                        ? new Date(
                                                                            donation.donorConfirmedAt
                                                                        ).toLocaleString()
                                                                        : '--'}
                                                                </td>

                                                                <td>
                                                                    <span
                                                                        className={`badge ${getDonationStatusClass(
                                                                            donation.status
                                                                        )}`}
                                                                    >
                                                                        {getDonationStatus(
                                                                            donation.status
                                                                        )}
                                                                    </span>
                                                                </td>

                                                                <td>
                                                                    {isPending ? (
                                                                        <div className="d-flex flex-wrap gap-2">
                                                                            <button
                                                                                type="button"
                                                                                className="btn btn-sm btn-success"
                                                                                onClick={() =>
                                                                                    handleDonationAction(
                                                                                        donation,
                                                                                        'confirm'
                                                                                    )
                                                                                }
                                                                                disabled={isProcessing}
                                                                            >
                                                                                {isProcessing
                                                                                    ? 'Processing...'
                                                                                    : 'Confirm'}
                                                                            </button>

                                                                            <button
                                                                                type="button"
                                                                                className="btn btn-sm btn-outline-danger"
                                                                                onClick={() =>
                                                                                    handleDonationAction(
                                                                                        donation,
                                                                                        'dispute'
                                                                                    )
                                                                                }
                                                                                disabled={isProcessing}
                                                                            >
                                                                                Dispute
                                                                            </button>
                                                                        </div>
                                                                    ) : (
                                                                        <span className="text-muted small">
                                                                            No action available
                                                                        </span>
                                                                    )}
                                                                </td>
                                                            </tr>
                                                        )
                                                    })}
                                                </tbody>
                                            </table>
                                        </div>
                                    )}

                                    {pendingDonations.length > 0 && (
                                        <p className="small text-warning mt-3 mb-0">
                                            {pendingDonations.length} donation
                                            confirmation(s) are waiting for
                                            your verification.
                                        </p>
                                    )}
                                    {cancelledDonations.length > 0 && (
                                        <div className="alert alert-secondary mt-3 mb-0">
                                            {cancelledDonations.length} pending donation
                                            confirmation(s) were cancelled when this request
                                            was closed. They remain visible in the donation history.
                                        </div>
                                    )}
                                </div>
                            </div>
                        </div>
                    )
                })}
            </div>
        </section>
    )
}

export default RequesterDonationConfirmations