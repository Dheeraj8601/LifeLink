import apiClient from '../../../core/api/apiClient'

const notificationApiService = {
    getMyNotifications: async (pageNumber = 1, pageSize = 20) => {
        const response = await apiClient.get('/notifications', {
            params: {
                pageNumber,
                pageSize,
            },
        })

        return response.data
    },

    markAsRead: async (notificationId) => {
        await apiClient.patch(
            `/notifications/${notificationId}/read`
        )
    },

    markAllAsRead: async () => {
        const response = await apiClient.patch(
            '/notifications/read-all'
        )

        return response.data
    },
}

export default notificationApiService