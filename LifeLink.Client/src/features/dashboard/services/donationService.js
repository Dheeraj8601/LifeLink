import apiClient from '../../../core/api/apiClient'

const donationService = {
    // Donor confirms that the donation actually took place.
    confirmDonationByDonor: async (bloodRequestId) => {
        const response = await apiClient.post(
            `/donations/blood-requests/${bloodRequestId}/confirm`
        )

        return response.data
    },

    // Donor: get donation history.
    getMyDonations: async () => {
        const response = await apiClient.get('/donations/mine')
        return response.data
    },

    // Requester: get donations submitted for a specific request.
    getDonationsForRequest: async (bloodRequestId) => {
        const response = await apiClient.get(
            `/donations/blood-requests/${bloodRequestId}`
        )

        return response.data
    },

    // Requester confirms the donor's donation.
    confirmDonationByRequester: async (donationId) => {
        const response = await apiClient.patch(
            `/donations/${donationId}/confirm`
        )

        return response.data
    },

    // Requester disputes the donor's donation.
    disputeDonation: async (donationId) => {
        const response = await apiClient.patch(
            `/donations/${donationId}/dispute`
        )

        return response.data
    },
}

export default donationService