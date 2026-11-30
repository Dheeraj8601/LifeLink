
import { useState } from 'react'
import { Link } from 'react-router-dom'

import Navbar from '../../../components/layout/Navbar'
import Footer from '../../../components/layout/Footer'
import FormInput from '../../../components/common/FormInput'
import AuthLayout from '../components/AuthLayout'
import authService from '../services/authService'

function ForgotPasswordPage() {
    const [email, setEmail] = useState('')
    const [message, setMessage] = useState('')
    const [error, setError] = useState('')
    const [loading, setLoading] = useState(false)

    const handleSubmit = async (e) => {
        e.preventDefault()

        setMessage('')
        setError('')
        setLoading(true)

        try {
            const result = await authService.forgotPassword(
                email.trim()
            )

            setMessage(result.message)
        } catch (err) {
            setError(
                err.message ||
                'Unable to process your request. Please try again.'
            )
        } finally {
            setLoading(false)
        }
    }

    return (
        <>
            <Navbar />

            <main>
                <AuthLayout
                    title="Forgot Password?"
                    subtitle="Enter your registered email address to receive a password reset link."
                >
                    {message && (
                        <div className="alert alert-success" role="alert">
                            {message}
                        </div>
                    )}

                    {error && (
                        <div className="alert alert-danger" role="alert">
                            {error}
                        </div>
                    )}

                    <form onSubmit={handleSubmit}>
                        <FormInput
                            label="Email Address"
                            type="email"
                            name="email"
                            value={email}
                            onChange={(e) => setEmail(e.target.value)}
                            placeholder="Enter your registered email"
                            required
                            disabled={loading}
                        />

                        <button
                            type="submit"
                            className="btn btn-danger w-100"
                            disabled={loading}
                        >
                            {loading
                                ? 'Sending...'
                                : 'Send Reset Link'}
                        </button>
                    </form>

                    <div className="text-center mt-4">
                        <Link
                            to="/login"
                            className="text-danger fw-semibold text-decoration-none"
                        >
                            Back to Login
                        </Link>
                    </div>
                </AuthLayout>
            </main>

            <Footer />
        </>
    )
}

export default ForgotPasswordPage
