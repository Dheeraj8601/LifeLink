
import { useCallback, useEffect, useState } from 'react'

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

const getErrorMessage = error =>
    error?.message ||
    error?.data?.message ||
    'Something went wrong. Please try again.'

function DonorInvitations() {
    const [invitations, setInvitations] = useState([])
    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState('')
    const [actionError, setActionError] = useState('')
    const [actionMessage, setActionMessage] = useState('')
    const [processingId, setProcessingId] = useState(null)

    const { invitationVersion } = useNotifications()

    const loadInvitations = useCallback(async () => {
        setIsLoading(true)
        setError('')

        try {
            const result =
                await donorInvitationService.getMyInvitations()

            const items = Array.isArray(result)
                ? result
                : result?.items ?? result?.data ?? []

            setInvitations(items)
        } catch (err) {
            setError(getErrorMessage(err))
        } finally {
            setIsLoading(false)
        }
    }, [])

    useEffect(() => {
        loadInvitations()
    }, [loadInvitations, invitationVersion])

    const handleRespond = async (invitation, status) => {
        const invitationId = getInvitationId(invitation)

        setProcessingId(invitationId)
        setActionError('')
        setActionMessage('')

        try {
            await donorInvitationService.respondToInvitation(
                invitationId,
                status
            )

            setActionMessage(
                `Invitation ${status.toLowerCase()} successfully.`
            )

            await loadInvitations()
        } catch (err) {
            setActionError(getErrorMessage(err))
        } finally {
            setProcessingId(null)
        }
    }

    return (
        <section className="mt-5">
            <div className="d-flex flex-wrap justify-content-between align-items-center mb-3 gap-2">
                <div>
                    <h3 className="fw-bold mb-1">Personal Invitations</h3>
                    <p className="text-muted mb-0">
                        Blood request invitations sent directly to you.
                    </p>
                </div>

                <button
                    type="button"
                    className="btn btn-outline-danger btn-sm"
                    onClick={loadInvitations}
                    disabled={isLoading}
                >
                    {isLoading ? 'Refreshing...' : 'Refresh'}
                </button>
            </div>

            {actionMessage && (
                <div className="alert alert-success">
                    {actionMessage}
                </div>
            )}

            {actionError && (
                <div className="alert alert-danger">
                    {actionError}
                </div>
            )}

            {isLoading ? (
                <div className="alert alert-info">
                    Loading your invitations...
                </div>
            ) : error ? (
                <div className="alert alert-danger">
                    {error}
                    <button
                        type="button"
                        className="btn btn-sm btn-outline-danger ms-3"
                        onClick={loadInvitations}
                    >
                        Retry
                    </button>
                </div>
            ) : invitations.length === 0 ? (
                <div className="card shadow-sm border-0">
                    <div className="card-body text-center py-4">
                        <h5>No invitations yet</h5>
                        <p className="text-muted mb-0">
                            When a requester invites you to donate blood,
                            the invitation will appear here.
                        </p>
                    </div>
                </div>
            ) : (
                <div className="row g-3">
                    {invitations.map(invitation => {
                        const invitationId = getInvitationId(invitation)
                        const status = getStatus(invitation.status)
                        const isPending = status === 'Pending'
                        const isProcessing = processingId === invitationId

                        return (
                            <div
                                className="col-12"
                                key={invitationId}
                            >
                                <div className="card shadow-sm border-0">
                                    <div className="card-body">
                                        <div className="d-flex flex-wrap justify-content-between align-items-start gap-2">
                                            <div>
                                                <h5 className="mb-1">
                                                    {invitation.hospitalName ||
                                                        'Blood donation request'}
                                                </h5>

                                                <p className="text-muted mb-2">
                                                    {invitation.hospitalAddress || 'Hospital address not available'}
                                                </p>
                                            </div>

                                            <span className={`badge ${getStatusClass(invitation.status)}`}>
                                                {status}
                                            </span>
                                        </div>

                                        <div className="row g-3 mt-1">
                                            <div className="col-6 col-md-3">
                                                <small className="text-muted">
                                                    Blood Group
                                                </small>
                                                <div className="fw-bold text-danger">
                                                    {invitation.bloodGroup || '--'}
                                                </div>
                                            </div>

                                            <div className="col-6 col-md-3">
                                                <small className="text-muted">
                                                    Units Required
                                                </small>
                                                <div className="fw-bold">
                                                    {invitation.unitsRequired ?? '--'}
                                                </div>
                                            </div>

                                            <div className="col-6 col-md-3">
                                                <small className="text-muted">
                                                    Urgency
                                                </small>
                                                <div className="fw-bold">
                                                    {invitation.urgency || '--'}
                                                </div>
                                            </div>

                                            <div className="col-6 col-md-3">
                                                <small className="text-muted">
                                                    Invited On
                                                </small>
                                                <div className="fw-bold">
                                                    {invitation.createdAt
                                                        ? new Date(invitation.createdAt).toLocaleDateString()
                                                        : '--'}
                                                </div>
                                            </div>
                                        </div>

                                        {invitation.description && (
                                            <p className="mt-3 mb-0">
                                                {invitation.description}
                                            </p>
                                        )}

                                        {isPending && (
                                            <div className="d-flex flex-wrap gap-2 mt-3">
                                                <button
                                                    type="button"
                                                    className="btn btn-success"
                                                    onClick={() =>
                                                        handleRespond(
                                                            invitation,
                                                            'Accepted'
                                                        )
                                                    }
                                                    disabled={isProcessing}
                                                >
                                                    {isProcessing
                                                        ? 'Updating...'
                                                        : 'Accept invitation'}
                                                </button>

                                                <button
                                                    type="button"
                                                    className="btn btn-outline-danger"
                                                    onClick={() =>
                                                        handleRespond(
                                                            invitation,
                                                            'Declined'
                                                        )
                                                    }
                                                    disabled={isProcessing}
                                                >
                                                    Decline
                                                </button>
                                            </div>
                                        )}
                                    </div>
                                </div>
                            </div>
                        )
                    })}
                </div>
            )}
        </section>
    )
}

export default DonorInvitations
