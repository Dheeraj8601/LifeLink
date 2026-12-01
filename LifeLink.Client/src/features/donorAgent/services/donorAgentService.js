
import apiClient from '../../../core/api/apiClient'

const donorAgentService = {
    sendMessage: async (message) => {
        const response = await apiClient.post(
            '/ai/donor-agent/message',
            {
                message,
            }
        )

        return response.data
    },
}

export default donorAgentService
