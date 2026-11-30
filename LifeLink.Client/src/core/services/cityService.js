
import apiClient from '../api/apiClient'

const cityService = {
    getAllCities: async () => {
        const response = await apiClient.get('/cities')
        return response.data
    },

    createCity: async (cityData) => {
        const response = await apiClient.post('/admin/cities', cityData)
        return response.data
    },
}

export default cityService
