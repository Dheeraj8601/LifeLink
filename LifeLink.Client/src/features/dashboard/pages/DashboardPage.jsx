import { useEffect, useState } from 'react'
import { useLocation } from 'react-router-dom'

import Navbar from '../../../components/layout/Navbar'
import Footer from '../../../components/layout/Footer'

import { useAuth } from '../../authentication/context/AuthContext'
import { useNotifications } from '../../notifications/context/NotificationContext'
import DonorAIAssistant from '../../donorAgent/components/DonorAIAssistant'
import DashboardCard from '../components/DashboardCard'
import RequesterDashboard from '../components/RequesterDashboard'
import DonorOpenRequests from '../components/DonorOpenRequests'
import MyResponses from '../components/MyResponses'
import RequesterInvitations from '../components/RequesterInvitations'
import DonorInvitations from '../components/DonorInvitations'
import DonorDonationConfirmation from '../components/DonorDonationConfirmation'
import RequesterDonationConfirmations from '../components/RequesterDonationConfirmations'

import donorService from '../services/donorService'
import bloodRequestService from '../../bloodRequests/services/bloodRequestService'

import AdminDashboard from '../../admin/pages/AdminDashboard'

import './DashboardPage.css'

// Format an API date without accidentally shifting the calendar date
// because of the browser's local timezone.
const formatDate = (dateValue) => {
    if (!dateValue) {
        return '--'
    }

    const date = new Date(`${String(dateValue).slice(0, 10)}T00:00:00`)

    if (Number.isNaN(date.getTime())) {
        return '--'
    }

    return date.toLocaleDateString('en-IN', {
        day: '2-digit',
        month: 'short',
        year: 'numeric',
    })
}

const getDaysRemaining = (nextEligibleDate) => {
    if (!nextEligibleDate) {
        return 0
    }

    const today = new Date()
    const todayUtc = Date.UTC(
        today.getFullYear(),
        today.getMonth(),
        today.getDate()
    )

    const eligibleDate = new Date(
        `${String(nextEligibleDate).slice(0, 10)}T00:00:00Z`
    )

    if (Number.isNaN(eligibleDate.getTime())) {
        return 0
    }

    const difference = eligibleDate.getTime() - todayUtc

    return Math.max(0, Math.ceil(difference / (1000 * 60 * 60 * 24)))
}

function DashboardPage() {
    const { user } = useAuth()
    const location = useLocation()

    const { donationVersion, bloodRequestVersion } = useNotifications()

    const highlightRequestId =
        location.state?.highlightRequestId

    // Normalize the role because the API may return different casing.
    const userRole = String(user?.Role ?? user?.role ?? '')
        .trim()
        .toLowerCase()

    const isAdmin = userRole === 'admin'
    const isDonor = userRole === 'donor'
    const isRequester = userRole === 'requester'

    const [donorProfile, setDonorProfile] = useState(null)
    const [isLoadingProfile, setIsLoadingProfile] = useState(true)
    const [profileError, setProfileError] = useState(null)

    const [bloodRequests, setBloodRequests] = useState([])
    const [isLoadingRequests, setIsLoadingRequests] = useState(true)
    const [requestsError, setRequestsError] = useState(null)

    const [isUpdatingAvailability, setIsUpdatingAvailability] = useState(false)
    const [availabilityError, setAvailabilityError] = useState(null)
    const [availabilityMessage, setAvailabilityMessage] = useState(null)

    // Load donor profile.
    // donationVersion changes when a requester confirms a donation.
    // Reloading the profile immediately reflects the new cooldown.
    useEffect(() => {
        if (!isDonor) {
            setIsLoadingProfile(false)
            return
        }

        let isMounted = true

        const fetchDonorProfile = async () => {
            setIsLoadingProfile(true)
            setProfileError(null)

            try {
                const profile = await donorService.getMyProfile()

                if (isMounted) {
                    setDonorProfile(profile)
                }
            } catch (error) {
                if (isMounted) {
                    setProfileError(
                        error.message || 'Failed to load donor profile.'
                    )
                }
            } finally {
                if (isMounted) {
                    setIsLoadingProfile(false)
                }
            }
        }

        fetchDonorProfile()

        return () => {
            isMounted = false
        }
    }, [isDonor, donationVersion])

    // Load requester blood requests.
    // bloodRequestVersion changes when an expiration notification arrives.
    useEffect(() => {
        if (!isRequester) {
            setIsLoadingRequests(false)
            return
        }

        let isMounted = true

        const fetchBloodRequests = async () => {
            try {
                const requests =
                    await bloodRequestService.getMyBloodRequests()

                if (isMounted) {
                    setBloodRequests(requests)
                }
            } catch (error) {
                if (isMounted) {
                    setRequestsError(
                        error.message || 'Failed to load your blood requests.'
                    )
                }
            } finally {
                if (isMounted) {
                    setIsLoadingRequests(false)
                }
            }
        }

        fetchBloodRequests()

        return () => {
            isMounted = false
        }
    }, [isRequester, bloodRequestVersion])

    // Update donor availability.
    const handleAvailabilityChange = async (newAvailability) => {
        if (
            !donorProfile ||
            donorProfile.isAvailable === newAvailability
        ) {
            return
        }

        // Frontend protection. Backend also enforces this rule.
        if (newAvailability && donorProfile.isInCooldown) {
            setAvailabilityError(
                `You cannot become available during your donation cooldown. ` +
                `Your next eligible date is ${formatDate(
                    donorProfile.nextEligibleDate
                )}.`
            )
            return
        }

        setIsUpdatingAvailability(true)
        setAvailabilityError(null)
        setAvailabilityMessage(null)

        try {
            await donorService.updateAvailability(newAvailability)

            setDonorProfile(previousProfile => ({
                ...previousProfile,
                isAvailable: newAvailability,
            }))

            setAvailabilityMessage(
                newAvailability
                    ? 'You are now available for blood donation requests.'
                    : 'Your availability has been updated to unavailable.'
            )
        } catch (error) {
            setAvailabilityError(
                error.message || 'Failed to update availability.'
            )

            // Refresh the profile if the backend rejected the operation.
            // This keeps the displayed cooldown information authoritative.
            if (error.status === 409) {
                try {
                    const profile = await donorService.getMyProfile()
                    setDonorProfile(profile)
                } catch (profileRefreshError) {
                    console.error(
                        'Failed to refresh donor profile:',
                        profileRefreshError
                    )
                }
            }
        } finally {
            setIsUpdatingAvailability(false)
        }
    }

    const handleRefreshProfile = async () => {
        setIsLoadingProfile(true)
        setProfileError(null)

        try {
            const profile = await donorService.getMyProfile()
            setDonorProfile(profile)
        } catch (error) {
            setProfileError(
                error.message || 'Failed to refresh donor profile.'
            )
        } finally {
            setIsLoadingProfile(false)
        }
    }

    // Refresh requester requests after reopening.
    const refreshBloodRequests = async () => {
        const requests = await bloodRequestService.getMyBloodRequests()
        setBloodRequests(requests)
    }

    if (isAdmin) {
        return <AdminDashboard />
    }

    const isInCooldown = Boolean(donorProfile?.isInCooldown)

    const daysRemaining = getDaysRemaining(
        donorProfile?.nextEligibleDate
    )

    return (
        <>
            <Navbar />

            {/* Donor AI Assistant is mounted independently of dashboard content. */}
            {isDonor && <DonorAIAssistant />}

            {isRequester ? (
                <>
                    <RequesterDashboard
                        bloodRequests={bloodRequests}
                        isLoading={isLoadingRequests}
                        error={requestsError}
                        highlightRequestId={highlightRequestId}
                        onRefreshRequests={refreshBloodRequests}
                    />

                    {!isLoadingRequests && !requestsError && (
                        <>
                            <div className="container pb-4">
                                <RequesterInvitations
                                    bloodRequests={bloodRequests}
                                />
                            </div>

                            <RequesterDonationConfirmations
                                bloodRequests={bloodRequests}
                            />
                        </>
                    )}
                </>
            ) : (
                <main className="dashboard-container container py-5">
                    <div className="dashboard-header">
                        <div className="dashboard-welcome">
                            <h1>
                                Welcome, {user?.fullName || user?.FullName || 'Donor'}!
                            </h1>

                            <p>
                                Welcome to your LifeLink dashboard.
                            </p>
                        </div>

                        <div className="availability-control">
                            <span className="availability-label">
                                Donor Status:
                            </span>

                            <div
                                className={`availability-switch ${donorProfile?.isAvailable
                                    ? 'status-available'
                                    : 'status-unavailable'
                                    }`}
                            >
                                <button
                                    type="button"
                                    className={`availability-option ${donorProfile?.isAvailable
                                        ? 'active'
                                        : ''
                                        }`}
                                    onClick={() =>
                                        handleAvailabilityChange(true)
                                    }
                                    disabled={
                                        isLoadingProfile ||
                                        isUpdatingAvailability ||
                                        !donorProfile ||
                                        isInCooldown
                                    }
                                    aria-pressed={donorProfile?.isAvailable}
                                    title={
                                        isInCooldown
                                            ? 'You cannot become available during your donation cooldown.'
                                            : 'Set yourself as available'
                                    }
                                >
                                    <span>Available</span>
                                    <span className="status-indicator available-indicator" />
                                </button>

                                <button
                                    type="button"
                                    className={`availability-option ${donorProfile &&
                                        !donorProfile.isAvailable
                                        ? 'active'
                                        : ''
                                        }`}
                                    onClick={() =>
                                        handleAvailabilityChange(false)
                                    }
                                    disabled={
                                        isLoadingProfile ||
                                        isUpdatingAvailability ||
                                        !donorProfile
                                    }
                                    aria-pressed={
                                        donorProfile
                                            ? !donorProfile.isAvailable
                                            : false
                                    }
                                >
                                    <span>Unavailable</span>
                                    <span className="status-indicator unavailable-indicator" />
                                </button>
                            </div>
                        </div>
                    </div>

                    {isLoadingProfile && (
                        <div className="alert alert-info">
                            Loading your donor profile...
                        </div>
                    )}

                    {profileError && (
                        <div className="alert alert-danger" role="alert">
                            {profileError}

                            <button
                                type="button"
                                className="btn btn-sm btn-outline-danger ms-3"
                                onClick={handleRefreshProfile}
                            >
                                Retry
                            </button>
                        </div>
                    )}

                    {availabilityError && (
                        <div className="alert alert-danger" role="alert">
                            {availabilityError}
                        </div>
                    )}

                    {availabilityMessage && (
                        <div className="alert alert-success" role="alert">
                            {availabilityMessage}
                        </div>
                    )}

                    {!isLoadingProfile && donorProfile && (
                        <>
                            <div className="row g-4 dashboard-cards">
                                <div className="col-md-4">
                                    <DashboardCard
                                        title="Blood Group"
                                        value={donorProfile.bloodGroup || '--'}
                                        icon="🩸"
                                        description="Your registered blood group"
                                    />
                                </div>

                                <div className="col-md-4">
                                    <DashboardCard
                                        title="Location"
                                        value={
                                            donorProfile.cityName
                                                ? `${donorProfile.cityName}, ${donorProfile.cityState}`
                                                : '--'
                                        }
                                        icon="📍"
                                        description="Your registered city"
                                    />
                                </div>

                                <div className="col-md-4">
                                    <DashboardCard
                                        title="Availability"
                                        value={
                                            donorProfile.isAvailable
                                                ? 'Available'
                                                : 'Unavailable'
                                        }
                                        icon={
                                            donorProfile.isAvailable
                                                ? '🟢'
                                                : '🔴'
                                        }
                                        description="Donor availability status"
                                    />
                                </div>
                            </div>

                            {/* Donation cooldown information */}
                            {donorProfile.lastDonationDate && (
                                <section className="card border-0 shadow-sm mt-4">
                                    <div className="card-body p-4">
                                        <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
                                            <div>
                                                <h4 className="fw-bold mb-1">
                                                    Donation Recovery Period
                                                </h4>

                                                <p className="text-muted mb-0">
                                                    Information about your latest confirmed donation.
                                                </p>
                                            </div>

                                            <span
                                                className={`badge ${isInCooldown
                                                    ? 'bg-warning text-dark'
                                                    : 'bg-success'
                                                    }`}
                                            >
                                                {isInCooldown
                                                    ? 'Cooldown Active'
                                                    : 'Cooldown Completed'}
                                            </span>
                                        </div>

                                        <div className="row g-3">
                                            <div className="col-md-4">
                                                <div className="p-3 bg-light rounded h-100">
                                                    <small className="text-muted d-block mb-1">
                                                        Last donation date
                                                    </small>

                                                    <h5 className="fw-bold mb-0">
                                                        {formatDate(
                                                            donorProfile.lastDonationDate
                                                        )}
                                                    </h5>
                                                </div>
                                            </div>

                                            <div className="col-md-4">
                                                <div className="p-3 bg-light rounded h-100">
                                                    <small className="text-muted d-block mb-1">
                                                        Next eligible date
                                                    </small>

                                                    <h5 className="fw-bold mb-0">
                                                        {formatDate(
                                                            donorProfile.nextEligibleDate
                                                        )}
                                                    </h5>
                                                </div>
                                            </div>

                                            <div className="col-md-4">
                                                <div className="p-3 bg-light rounded h-100">
                                                    <small className="text-muted d-block mb-1">
                                                        Cooldown duration
                                                    </small>

                                                    <h5 className="fw-bold mb-0">
                                                        {donorProfile.cooldownDays} days
                                                    </h5>
                                                </div>
                                            </div>
                                        </div>

                                        {isInCooldown ? (
                                            <div className="alert alert-warning mt-3 mb-0">
                                                <div className="d-flex align-items-start gap-2">
                                                    <span
                                                        className="fs-5"
                                                        aria-hidden="true"
                                                    >
                                                        🔒
                                                    </span>

                                                    <div>
                                                        <strong>
                                                            Your availability is temporarily locked.
                                                        </strong>

                                                        <p className="mb-1 mt-1">
                                                            You cannot enable your donor availability during the recovery period.
                                                        </p>

                                                        <strong>
                                                            {daysRemaining} day(s) remaining
                                                        </strong>

                                                        <div className="small mt-1">
                                                            You can choose to become available again on{' '}
                                                            {formatDate(
                                                                donorProfile.nextEligibleDate
                                                            )}.
                                                        </div>
                                                    </div>
                                                </div>
                                            </div>
                                        ) : (
                                            <div className="alert alert-success mt-3 mb-0">
                                                Your donation cooldown has ended.
                                                You can now choose whether to make
                                                yourself available for new requests.
                                            </div>
                                        )}
                                    </div>
                                </section>
                            )}

                            {!donorProfile.lastDonationDate && (
                                <div className="alert alert-info mt-4">
                                    You have no confirmed donation history yet.
                                    Your cooldown information will appear here
                                    after your first confirmed donation.
                                </div>
                            )}

                            <div className="d-flex justify-content-end mt-3">
                                <button
                                    type="button"
                                    className="btn btn-outline-secondary btn-sm"
                                    onClick={handleRefreshProfile}
                                    disabled={isLoadingProfile}
                                >
                                    {isLoadingProfile
                                        ? 'Refreshing...'
                                        : 'Refresh Donor Status'}
                                </button>
                            </div>
                        </>
                    )}

                    {/* Existing personal invitation feature */}
                    <DonorInvitations />

                    {/* Existing donation confirmation feature */}
                    <DonorDonationConfirmation />

                    {/* Existing open blood requests feature */}
                    <DonorOpenRequests />

                    {/* Existing donor responses feature */}
                    <section className="mt-5">
                        <MyResponses />
                    </section>
                </main>
            )}

            <Footer />
        </>
    )
}

export default DashboardPage