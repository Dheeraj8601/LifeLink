
import apiClient from '../../../core/api/apiClient'

const donorInvitationService = {
    // Requester: invite a donor for a specific blood request.
    sendInvitation: async (bloodRequestId, donorProfileId, radiusKm = 20) => {
        const response = await apiClient.post(
            `/blood-requests/${bloodRequestId}/invitations/${donorProfileId}`,
            null,
            {
                params: { radiusKm },
            }
        )

        return response.data
    },

    // Requester: get invitations sent for a blood request.
    getRequestInvitations: async (bloodRequestId) => {
        const response = await apiClient.get(
            `/blood-requests/${bloodRequestId}/invitations`
        )

        return response.data
    },

    // Requester: cancel a pending invitation.
    cancelInvitation: async (invitationId) => {
        const response = await apiClient.delete(
            `/donor-invitations/${invitationId}`
        )

        return response.data
    },

    // Donor: get invitations received by the logged-in donor.
    getMyInvitations: async () => {
        const response = await apiClient.get(
            '/donor-invitations/my-invitations'
        )

        return response.data
    },

    // Donor: accept or decline an invitation.
    respondToInvitation: async (invitationId, status) => {
        const response = await apiClient.patch(
            `/donor-invitations/${invitationId}/respond`,
            { status }
        )

        return response.data
    },
}

export default donorInvitationService
