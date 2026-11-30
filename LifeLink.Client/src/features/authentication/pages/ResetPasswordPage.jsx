
import { useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'

import Navbar from '../../../components/layout/Navbar'
import Footer from '../../../components/layout/Footer'
import FormInput from '../../../components/common/FormInput'
import AuthLayout from '../components/AuthLayout'
import authService from '../services/authService'

function ResetPasswordPage() {
    const [searchParams] = useSearchParams()
    const navigate = useNavigate()

    const token = searchParams.get('token')

    const [password, setPassword] = useState('')
    const [confirmPassword, setConfirmPassword] = useState('')

    const [error, setError] = useState('')
    const [success, setSuccess] = useState('')
    const [loading, setLoading] = useState(false)

    const handleSubmit = async (e) => {
        e.preventDefault()

        setError('')
        setSuccess('')

        if (!token) {
            setError('Invalid password reset link.')
            return
        }

        if (password.length < 8) {
            setError('Password must contain at least 8 characters.')
            return
        }

        if (password !== confirmPassword) {
            setError('Passwords do not match.')
            return
        }

        setLoading(true)

        try {
            const result = await authService.resetPassword(
                token,
                password
            )

            setSuccess(result.message)

            setPassword('')
            setConfirmPassword('')

            setTimeout(() => {
                navigate('/login', {
                    replace: true,
                    state: {
                        message: 'Password reset successful. Please log in.',
                    },
                })
            }, 2000)
        } catch (err) {
            setError(
                err.message ||
                'Unable to reset password. The link may have expired.'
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
                    title="Reset Password"
                    subtitle="Choose a new password for your LifeLink account."
                >
                    {error && (
                        <div className="alert alert-danger" role="alert">
                            {error}
                        </div>
                    )}

                    {success && (
                        <div className="alert alert-success" role="alert">
                            {success}
                        </div>
                    )}

                    {!token ? (
                        <div className="text-center">
                            <p className="text-danger">
                                This password reset link is invalid.
                            </p>

                            <Link
                                to="/forgot-password"
                                className="btn btn-danger"
                            >
                                Request New Link
                            </Link>
                        </div>
                    ) : (
                        <form onSubmit={handleSubmit}>
                            <FormInput
                                label="New Password"
                                type="password"
                                name="newPassword"
                                value={password}
                                onChange={(e) =>
                                    setPassword(e.target.value)
                                }
                                placeholder="Enter new password"
                                required
                                disabled={loading}
                            />

                            <FormInput
                                label="Confirm New Password"
                                type="password"
                                name="confirmPassword"
                                value={confirmPassword}
                                onChange={(e) =>
                                    setConfirmPassword(e.target.value)
                                }
                                placeholder="Confirm new password"
                                required
                                disabled={loading}
                            />

                            <button
                                type="submit"
                                className="btn btn-danger w-100"
                                disabled={loading || !!success}
                            >
                                {loading
                                    ? 'Resetting...'
                                    : 'Reset Password'}
                            </button>
                        </form>
                    )}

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

export default ResetPasswordPage
