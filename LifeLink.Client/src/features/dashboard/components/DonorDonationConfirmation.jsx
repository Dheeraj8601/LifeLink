import { useCallback, useEffect, useMemo, useState } from 'react'

import donorService from '../services/donorService'
import donorInvitationService from '../services/donorInvitationService'
import donationService from '../services/donationService'

import { useNotifications } from '../../notifications/context/NotificationContext'

const getInvitationStatus = (status) => {
    if (typeof status === 'number') {
        return {
            1: 'Pending',
            2: 'Accepted',
            3: 'Declined',
            4: 'Cancelled',
        }[status] || 'Unknown'
    }

    return String(status || 'Unknown')
}

const getDonationStatus = (status) => {
    const normalized = String(status || '').toLowerCase()

    if (normalized === 'pendingrequesterconfirmation') {
        return 'Awaiting requester confirmation'
    }

    if (normalized === 'confirmed') {
        return 'Confirmed by requester'
    }

    if (normalized === 'disputed') {
        return 'Disputed by requester'
    }

    if (normalized === 'cancelled' || normalized === '4') {
        return 'Cancelled due to request closure'
    }

    return status || 'Unknown'
}

const getDonationStatusClass = (status) => {
    const normalized = String(status || '').toLowerCase()

    if (normalized === 'confirmed') {
        return 'bg-success'
    }

    if (normalized === 'disputed') {
        return 'bg-danger'
    }

    if (normalized === 'pendingrequesterconfirmation') {
        return 'bg-warning text-dark'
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

function DonorDonationConfirmation() {
    const [eligibleRequests, setEligibleRequests] = useState([])
    const [donations, setDonations] = useState([])

    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState('')
    const [actionError, setActionError] = useState('')
    const [actionMessage, setActionMessage] = useState('')

    const [processingRequestId, setProcessingRequestId] = useState(null)

    const {
        responseStatusVersion,
        invitationVersion,
        donationVersion,
    } = useNotifications()

    const loadData = useCallback(async () => {
        setIsLoading(true)
        setError('')

        try {
            const [
                responsesResult,
                invitationsResult,
                donationsResult,
            ] = await Promise.all([
                donorService.getMyResponses(),
                donorInvitationService.getMyInvitations(),
                donationService.getMyDonations(),
            ])

            const responses = unwrapList(responsesResult)
            const invitations = unwrapList(invitationsResult)
            const donorDonations = unwrapList(donationsResult)

            // Only accepted normal responses are eligible.
            const acceptedResponses = responses
                .filter(response => response.responseStatus === 2)
                .map(response => ({
                    bloodRequestId: response.bloodRequestId,
                    hospitalName: response.hospitalName,
                    hospitalAddress: response.hospitalAddress,
                    bloodGroup: response.bloodGroup,
                    unitsRequired: response.unitsRequired,
                    requestStatus: response.requestStatus,
                    source: 'Response',
                }))
            // Only accepted personal invitations are eligible.
            const acceptedInvitations = invitations
                .filter(invitation =>
                    getInvitationStatus(invitation.status) === 'Accepted'
                )
                .map(invitation => ({
                    bloodRequestId: invitation.bloodRequestId,
                    hospitalName: invitation.hospitalName,
                    hospitalAddress: invitation.hospitalAddress,
                    bloodGroup: invitation.bloodGroup,
                    unitsRequired: invitation.unitsRequired,
                    source: 'Personal Invitation',
                    requestStatus: invitation.requestStatus,
                }))

            // A donor may have both an accepted response and an accepted
            // invitation for the same request. Keep only one entry.
            const requestMap = new Map()

                ;[...acceptedResponses, ...acceptedInvitations].forEach(request => {
                    const requestId = Number(request.bloodRequestId)

                    if (!requestId || requestMap.has(requestId)) {
                        return
                    }

                    requestMap.set(requestId, {
                        ...request,
                        bloodRequestId: requestId,
                    })
                })

            setEligibleRequests(Array.from(requestMap.values()))
            setDonations(donorDonations)
        } catch (err) {
            setError(getErrorMessage(err))
        } finally {
            setIsLoading(false)
        }
    }, [])

    useEffect(() => {
        loadData()
    }, [
        loadData,
        responseStatusVersion,
        invitationVersion,
        donationVersion,
    ])

    const donationsByRequestId = useMemo(() => {
        const map = new Map()

        donations.forEach(donation => {
            map.set(Number(donation.bloodRequestId), donation)
        })

        return map
    }, [donations])

    const handleConfirmDonation = async (request) => {
        const requestId = request.bloodRequestId

        const confirmed = window.confirm(
            'Confirm that you have completed this blood donation? ' +
            'The requester will be asked to verify your confirmation.'
        )

        if (!confirmed) {
            return
        }

        setProcessingRequestId(requestId)
        setActionError('')
        setActionMessage('')

        try {
            await donationService.confirmDonationByDonor(requestId)

            setActionMessage(
                'Your donation confirmation was submitted successfully. ' +
                'Please wait for the requester to verify it.'
            )

            await loadData()
        } catch (err) {
            setActionError(getErrorMessage(err))
        } finally {
            setProcessingRequestId(null)
        }
    }

    return (
        <section className="mt-5">
            <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
                <div>
                    <h3 className="fw-bold mb-1">
                        Donation Confirmation
                    </h3>

                    <p className="text-muted mb-0">
                        Confirm a donation only after you have actually
                        donated blood.
                    </p>
                </div>

                <button
                    type="button"
                    className="btn btn-outline-primary btn-sm"
                    onClick={loadData}
                    disabled={isLoading}
                >
                    {isLoading ? 'Refreshing...' : 'Refresh'}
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

            {isLoading ? (
                <div className="alert alert-info">
                    Loading your donation information...
                </div>
            ) : error ? (
                <div className="alert alert-danger" role="alert">
                    {error}

                    <button
                        type="button"
                        className="btn btn-sm btn-outline-danger ms-3"
                        onClick={loadData}
                    >
                        Retry
                    </button>
                </div>
            ) : (
                <>
                    <div className="card border-0 shadow-sm mb-4">
                        <div className="card-body">
                            <h5 className="fw-bold">
                                Accepted Requests
                            </h5>

                            <p className="text-muted">
                                Once you have completed the donation,
                                submit your confirmation here.
                            </p>

                            {eligibleRequests.length === 0 ? (
                                <div className="alert alert-light border mb-0">
                                    You do not have any accepted donation
                                    requests currently.
                                </div>
                            ) : (
                                <div className="row g-3">
                                    {eligibleRequests.map(request => {
                                        const requestId =
                                            request.bloodRequestId

                                        const existingDonation =
                                            donationsByRequestId.get(requestId)

                                        const alreadySubmitted =
                                            Boolean(existingDonation)

                                        const isProcessing =
                                            processingRequestId === requestId

                                        const normalizedRequestStatus = String(
                                            request.requestStatus ?? ''
                                        ).toLowerCase()

                                        const isRequestClosed = [
                                            'cancelled',
                                            'expired',
                                            'fulfilled',
                                            '3',
                                            '4',
                                            '5',
                                        ].includes(normalizedRequestStatus)

                                        return (
                                            <div
                                                className="col-12 col-lg-6"
                                                key={requestId}
                                            >
                                                <div className="card h-100 border">
                                                    <div className="card-body">
                                                        <div className="d-flex justify-content-between align-items-start gap-2">
                                                            <h6 className="fw-bold mb-2">
                                                                {request.hospitalName ||
                                                                    `Blood Request #${requestId}`}
                                                            </h6>

                                                            <span className="badge bg-primary">
                                                                {request.bloodGroup ||
                                                                    'Blood'}
                                                            </span>
                                                        </div>

                                                        <p className="text-muted small mb-2">
                                                            {request.hospitalAddress ||
                                                                'Hospital address not available'}
                                                        </p>

                                                        <div className="small mb-3">
                                                            <div>
                                                                <strong>
                                                                    Request ID:
                                                                </strong>{' '}
                                                                {requestId}
                                                            </div>

                                                            <div>
                                                                <strong>
                                                                    Units required:
                                                                </strong>{' '}
                                                                {request.unitsRequired ??
                                                                    'Not specified'}
                                                            </div>

                                                            <div>
                                                                <strong>
                                                                    Accepted through:
                                                                </strong>{' '}
                                                                {request.source}
                                                            </div>
                                                        </div>

                                                        {alreadySubmitted ? (
                                                            <div>
                                                                <span
                                                                    className={`badge ${getDonationStatusClass(
                                                                        existingDonation.status
                                                                    )}`}
                                                                >
                                                                    {getDonationStatus(existingDonation.status)}
                                                                </span>

                                                                {String(existingDonation.status).toLowerCase() === 'cancelled' ? (
                                                                    <p className="small text-muted mt-2 mb-0">
                                                                        This donation confirmation was cancelled because
                                                                        the blood request was closed.
                                                                    </p>
                                                                ) : (
                                                                    <p className="small text-muted mt-2 mb-0">
                                                                        You have already submitted a donation confirmation
                                                                        for this request.
                                                                    </p>
                                                                )}
                                                            </div>
                                                        ) : isRequestClosed ? (
                                                            <div className="alert alert-secondary mb-0">
                                                                This blood request is no longer active. Donation
                                                                confirmations cannot be submitted.
                                                            </div>
                                                        ) : (
                                                            <button
                                                                type="button"
                                                                className="btn btn-danger"
                                                                onClick={() => handleConfirmDonation(request)}
                                                                disabled={isProcessing}
                                                            >
                                                                {isProcessing ? 'Submitting...' : 'I Have Donated'}
                                                            </button>
                                                        )}
                                                    </div>
                                                </div>
                                            </div>
                                        )
                                    })}
                                </div>
                            )}
                        </div>
                    </div>

                    <div className="card border-0 shadow-sm">
                        <div className="card-body">
                            <div className="d-flex justify-content-between align-items-center mb-3">
                                <h5 className="fw-bold mb-0">
                                    My Donation History
                                </h5>

                                <span className="badge bg-primary">
                                    {donations.length}
                                </span>
                            </div>

                            {donations.length === 0 ? (
                                <p className="text-muted mb-0">
                                    Your donation confirmations will appear
                                    here after you submit one.
                                </p>
                            ) : (
                                <div className="table-responsive">
                                    <table className="table table-hover align-middle mb-0">
                                        <thead>
                                            <tr>
                                                <th>Request</th>
                                                <th>Hospital</th>
                                                <th>Blood Group</th>
                                                <th>Submitted</th>
                                                <th>Status</th>
                                            </tr>
                                        </thead>

                                        <tbody>
                                            {donations.map(donation => (
                                                <tr key={donation.id}>
                                                    <td>
                                                        #{donation.bloodRequestId}
                                                    </td>

                                                    <td>
                                                        {donation.hospitalName ||
                                                            'Hospital'}
                                                    </td>

                                                    <td>
                                                        {donation.bloodGroup ||
                                                            '--'}
                                                    </td>

                                                    <td>
                                                        {donation.donorConfirmedAt
                                                            ? new Date(
                                                                donation.donorConfirmedAt
                                                            ).toLocaleDateString()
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
                                                </tr>
                                            ))}
                                        </tbody>
                                    </table>
                                </div>
                            )}
                        </div>
                    </div>
                </>
            )}
        </section>
    )
}

export default DonorDonationConfirmation