
import apiClient from '../core/api/apiClient'

const chatbotService = {
    sendMessage: async (message) => {
        const response = await apiClient.post('/chatbot/message', {
            message
        })

        return response.data
    }
}

export default chatbotService
