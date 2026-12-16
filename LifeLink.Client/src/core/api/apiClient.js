
import axios from 'axios'

const apiBaseUrl =
    import.meta.env.VITE_API_BASE_URL ||
    (import.meta.env.DEV
        ? 'https://localhost:7269/api'
        : '')

if (!apiBaseUrl) {
    throw new Error(
        'VITE_API_BASE_URL is not configured. Please configure it in the deployment environment.'
    )
}

const apiClient = axios.create({
    baseURL: apiBaseUrl,
    withCredentials: true,
    headers: {
        'Content-Type': 'application/json',
    },
})

apiClient.interceptors.response.use(
    (response) => response,

    (error) => {
        const status = error.response?.status
        const requestUrl = error.config?.url || ''

        // Don't treat invalid login credentials as an expired session.
        if (
            status === 401 &&
            !requestUrl.toLowerCase().includes('/auth/login')
        ) {
            window.dispatchEvent(
                new Event('auth:unauthorized')
            )
        }

        const apiError = {
            status: status ?? null,
            message:
                error.response?.data?.message ||
                error.message ||
                'An unexpected error occurred.',
            data: error.response?.data ?? null,
        }

        return Promise.reject(apiError)
    }
)

export default apiClient
