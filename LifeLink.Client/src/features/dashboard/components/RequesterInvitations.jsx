
import { useCallback, useEffect, useState } from 'react'

import bloodRequestService from '../../bloodRequests/services/bloodRequestService'
import donorInvitationService from '../services/donorInvitationService'
import { useNotifications } from '../../notifications/context/NotificationContext'

const getStatus = (status) => {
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

const getStatusClass = (status) => {
    switch (getStatus(status).toLowerCase()) {
        case 'pending':
            return 'bg-warning text-dark'
        case 'accepted':
            return 'bg-success'
        case 'declined':
            return 'bg-danger'
        case 'cancelled':
            return 'bg-secondary'
        default:
            return 'bg-secondary'
    }
}

const getInvitationId = invitation =>
    invitation.id ?? invitation.invitationId

const getDonorProfileId = donor =>
    donor.donorId ?? donor.donorProfileId

const getErrorMessage = error =>
    error?.message ||
    error?.data?.message ||
    'Something went wrong. Please try again.'

function RequesterInvitations({ bloodRequests }) {
    const [nearbyDonors, setNearbyDonors] = useState({})
    const [invitations, setInvitations] = useState({})
    const [expandedRequests, setExpandedRequests] = useState({})
    const [loadingDonors, setLoadingDonors] = useState(null)
    const [loadingInvitations, setLoadingInvitations] = useState(null)
    const [sendingDonorId, setSendingDonorId] = useState(null)
    const [cancellingInvitationId, setCancellingInvitationId] = useState(null)
    const [errors, setErrors] = useState({})
    const [messages, setMessages] = useState({})

    const { invitationVersion } = useNotifications()

    const setRequestError = (requestId, message) => {
        setErrors(previous => ({
            ...previous,
            [requestId]: message,
        }))
    }

    const setRequestMessage = (requestId, message) => {
        setMessages(previous => ({
            ...previous,
            [requestId]: message,
        }))
    }

    const loadInvitations = useCallback(async (requestId) => {
        setLoadingInvitations(requestId)
        setRequestError(requestId, '')

        try {
            const result =
                await donorInvitationService.getRequestInvitations(requestId)

            const items = Array.isArray(result)
                ? result
                : result?.items ?? result?.data ?? []

            setInvitations(previous => ({
                ...previous,
                [requestId]: items,
            }))
        } catch (error) {
            setRequestError(requestId, getErrorMessage(error))
        } finally {
            setLoadingInvitations(null)
        }
    }, [])

    useEffect(() => {
        // Refresh invitation statuses after a real-time invitation event.
        Object.keys(expandedRequests).forEach(requestId => {
            if (expandedRequests[requestId]) {
                loadInvitations(Number(requestId))
            }
        })
    }, [invitationVersion, expandedRequests, loadInvitations])

    const loadNearbyDonors = async (requestId) => {
        setLoadingDonors(requestId)
        setRequestError(requestId, '')
        setRequestMessage(requestId, '')

        try {
            const result = await bloodRequestService.getNearbyDonors(
                requestId,
                20,
                1,
                10
            )

            const items = Array.isArray(result)
                ? result
                : result?.items ?? []

            setNearbyDonors(previous => ({
                ...previous,
                [requestId]: items,
            }))

            setExpandedRequests(previous => ({
                ...previous,
                [requestId]: true,
            }))

            await loadInvitations(requestId)
        } catch (error) {
            setRequestError(requestId, getErrorMessage(error))
        } finally {
            setLoadingDonors(null)
        }
    }

    const handleSendInvitation = async (requestId, donor) => {
        const donorProfileId = getDonorProfileId(donor)

        if (!donorProfileId) {
            setRequestError(
                requestId,
                'The donor profile ID was not available in the nearby donor result.'
            )
            return
        }

        setSendingDonorId(donorProfileId)
        setRequestError(requestId, '')
        setRequestMessage(requestId, '')

        try {
            await donorInvitationService.sendInvitation(
                requestId,
                donorProfileId,
                20
            )

            setRequestMessage(
                requestId,
                'Invitation sent successfully.'
            )

            await loadInvitations(requestId)
        } catch (error) {
            setRequestError(requestId, getErrorMessage(error))
        } finally {
            setSendingDonorId(null)
        }
    }

    const handleCancelInvitation = async (requestId, invitationId) => {
        const confirmed = window.confirm(
            'Are you sure you want to cancel this invitation?'
        )

        if (!confirmed) {
            return
        }

        setCancellingInvitationId(invitationId)
        setRequestError(requestId, '')
        setRequestMessage(requestId, '')

        try {
            await donorInvitationService.cancelInvitation(invitationId)

            setRequestMessage(
                requestId,
                'Invitation cancelled successfully.'
            )

            await loadInvitations(requestId)
        } catch (error) {
            setRequestError(requestId, getErrorMessage(error))
        } finally {
            setCancellingInvitationId(null)
        }
    }

    const getInvitationForDonor = (requestId, donorProfileId) => {
        return (invitations[requestId] || []).find(invitation =>
            Number(
                invitation.donorProfileId ??
                invitation.donorId
            ) === Number(donorProfileId)
        )
    }

    const openRequests = bloodRequests.filter(request =>
        ['open', 'partiallyfulfilled'].includes(
            String(request.status || '').replace(/\s/g, '').toLowerCase()
        )
    )

    if (openRequests.length === 0) {
        return null
    }

    return (
        <section className="mt-5">
            <div className="mb-3">
                <h3 className="fw-bold mb-1">Personal Donor Invitations</h3>
                <p className="text-muted mb-0">
                    Invite eligible nearby donors directly to your blood requests.
                </p>
            </div>

            <div className="d-flex flex-column gap-3">
                {openRequests.map(request => (
                    <div className="card shadow-sm border-0" key={request.id}>
                        <div className="card-body">
                            <div className="d-flex flex-wrap justify-content-between align-items-center gap-2">
                                <div>
                                    <h5 className="mb-1">
                                        {request.hospitalName}
                                    </h5>

                                    <div className="text-muted small">
                                        {request.bloodGroup} · {request.unitsRequired} unit(s)
                                    </div>
                                </div>

                                <span className="badge bg-danger">
                                    {request.status}
                                </span>
                            </div>

                            <button
                                type="button"
                                className="btn btn-outline-danger mt-3"
                                onClick={() => loadNearbyDonors(request.id)}
                                disabled={
                                    loadingDonors === request.id ||
                                    loadingInvitations === request.id
                                }
                            >
                                {loadingDonors === request.id
                                    ? 'Finding donors...'
                                    : 'Find donors to invite'}
                            </button>

                            {errors[request.id] && (
                                <div className="alert alert-danger mt-3 mb-0">
                                    {errors[request.id]}
                                </div>
                            )}

                            {messages[request.id] && (
                                <div className="alert alert-success mt-3 mb-0">
                                    {messages[request.id]}
                                </div>
                            )}

                            {expandedRequests[request.id] && (
                                <div className="mt-4">
                                    <div className="d-flex justify-content-between align-items-center mb-3">
                                        <h6 className="fw-bold mb-0">
                                            Eligible Nearby Donors
                                        </h6>

                                        <button
                                            type="button"
                                            className="btn btn-sm btn-link"
                                            onClick={() => loadInvitations(request.id)}
                                        >
                                            Refresh invitations
                                        </button>
                                    </div>

                                    {(nearbyDonors[request.id] || []).length === 0 ? (
                                        <div className="alert alert-warning">
                                            No eligible nearby donors were found.
                                        </div>
                                    ) : (
                                        <div className="d-flex flex-column gap-2">
                                            {nearbyDonors[request.id].map(donor => {
                                                const donorProfileId =
                                                    getDonorProfileId(donor)

                                                const invitation =
                                                    getInvitationForDonor(
                                                        request.id,
                                                        donorProfileId
                                                    )

                                                const invitationStatus =
                                                    invitation
                                                        ? getStatus(invitation.status)
                                                        : null

                                                const alreadyInvited =
                                                    Boolean(invitation)

                                                return (
                                                    <div
                                                        key={donorProfileId}
                                                        className="border rounded p-3"
                                                    >
                                                        <div className="d-flex flex-wrap justify-content-between align-items-center gap-2">
                                                            <div>
                                                                <strong>
                                                                    {donor.fullName ||
                                                                        donor.name ||
                                                                        `Donor #${donorProfileId}`}
                                                                </strong>

                                                                <div className="small text-muted">
                                                                    Blood group: {donor.bloodGroup || request.bloodGroup}
                                                                    {' · '}
                                                                    Distance: {donor.distanceKm ?? '--'} km
                                                                </div>
                                                            </div>

                                                            {alreadyInvited ? (
                                                                <div className="d-flex align-items-center gap-2">
                                                                    <span className={`badge ${getStatusClass(invitation.status)}`}>
                                                                        {invitationStatus}
                                                                    </span>

                                                                    {invitationStatus === 'Pending' && (
                                                                        <button
                                                                            type="button"
                                                                            className="btn btn-sm btn-outline-secondary"
                                                                            onClick={() =>
                                                                                handleCancelInvitation(
                                                                                    request.id,
                                                                                    getInvitationId(invitation)
                                                                                )
                                                                            }
                                                                            disabled={
                                                                                cancellingInvitationId ===
                                                                                getInvitationId(invitation)
                                                                            }
                                                                        >
                                                                            {cancellingInvitationId ===
                                                                            getInvitationId(invitation)
                                                                                ? 'Cancelling...'
                                                                                : 'Cancel'}
                                                                        </button>
                                                                    )}
                                                                </div>
                                                            ) : (
                                                                <button
                                                                    type="button"
                                                                    className="btn btn-sm btn-danger"
                                                                    onClick={() =>
                                                                        handleSendInvitation(
                                                                            request.id,
                                                                            donor
                                                                        )
                                                                    }
                                                                    disabled={
                                                                        sendingDonorId === donorProfileId
                                                                    }
                                                                >
                                                                    {sendingDonorId === donorProfileId
                                                                        ? 'Sending...'
                                                                        : 'Invite donor'}
                                                                </button>
                                                            )}
                                                        </div>
                                                    </div>
                                                )
                                            })}
                                        </div>
                                    )}

                                    <hr />

                                    <h6 className="fw-bold mb-3">
                                        Invitation History
                                    </h6>

                                    {loadingInvitations === request.id ? (
                                        <p className="text-muted">
                                            Loading invitations...
                                        </p>
                                    ) : (invitations[request.id] || []).length === 0 ? (
                                        <p className="text-muted mb-0">
                                            No invitations have been sent for this request.
                                        </p>
                                    ) : (
                                        <div className="table-responsive">
                                            <table className="table table-sm align-middle">
                                                <thead>
                                                    <tr>
                                                        <th>Donor</th>
                                                        <th>Status</th>
                                                        <th>Sent on</th>
                                                    </tr>
                                                </thead>
                                                <tbody>
                                                    {invitations[request.id].map(invitation => (
                                                        <tr key={getInvitationId(invitation)}>
                                                            <td>
                                                                {invitation.donorName ||
                                                                    invitation.fullName ||
                                                                    `Donor #${invitation.donorProfileId ?? invitation.donorId}`}
                                                            </td>
                                                            <td>
                                                                <span className={`badge ${getStatusClass(invitation.status)}`}>
                                                                    {getStatus(invitation.status)}
                                                                </span>
                                                            </td>
                                                            <td>
                                                                {invitation.createdAt
                                                                    ? new Date(invitation.createdAt).toLocaleString()
                                                                    : '--'}
                                                            </td>
                                                        </tr>
                                                    ))}
                                                </tbody>
                                            </table>
                                        </div>
                                    )}
                                </div>
                            )}
                        </div>
                    </div>
                ))}
            </div>
        </section>
    )
}

export default RequesterInvitations
