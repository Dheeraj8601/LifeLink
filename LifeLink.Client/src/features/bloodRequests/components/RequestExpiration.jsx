
import './RequestExpiration.css'
import { useEffect, useState } from 'react'

const formatDateTime = (value) => {
    if (!value) return 'Not available'

    const date = new Date(value)

    if (Number.isNaN(date.getTime())) {
        return 'Not available'
    }

    return date.toLocaleString('en-IN', {
        day: '2-digit',
        month: 'short',
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
    })
}

const getRemainingText = (expiresAt, now) => {
    if (!expiresAt) return 'Expiration time unavailable'

    const expiry = new Date(expiresAt).getTime()

    if (Number.isNaN(expiry)) {
        return 'Expiration time unavailable'
    }

    const difference = expiry - now

    if (difference <= 0) {
        return 'Waiting for server status update'
    }

    const totalMinutes = Math.floor(difference / 60000)
    const days = Math.floor(totalMinutes / 1440)
    const hours = Math.floor((totalMinutes % 1440) / 60)
    const minutes = totalMinutes % 60

    if (days > 0) return `${days}d ${hours}h remaining`
    if (hours > 0) return `${hours}h ${minutes}m remaining`

    return `${minutes}m remaining`
}

function RequestExpiration({
    expiresAt,
    status,
    compact = false,
}) {
    const [now, setNow] = useState(() => Date.now())

    useEffect(() => {
        const timer = window.setInterval(() => {
            setNow(Date.now())
        }, 60000)

        return () => window.clearInterval(timer)
    }, [])

    if (!expiresAt) return null

    const normalizedStatus = String(status ?? '')
        .replace(/[\s_-]/g, '')
        .toLowerCase()

    const isExpired = normalizedStatus === 'expired'
    const isFulfilled = normalizedStatus === 'fulfilled'
    const isCancelled = normalizedStatus === 'cancelled'

    const expiryTime = new Date(expiresAt).getTime()

    const deadlinePassed =
        !Number.isNaN(expiryTime) && expiryTime <= now

    const isUrgent =
        !isExpired &&
        !isFulfilled &&
        !isCancelled &&
        !deadlinePassed &&
        expiryTime - now <= 6 * 60 * 60 * 1000

    const wrapperClass = compact
        ? 'request-expiration request-expiration-compact'
        : 'request-expiration'

    const statusClass = isExpired
        ? 'is-expired'
        : isUrgent
            ? 'is-urgent'
            : ''

    return (
        <div className={`${wrapperClass} ${statusClass}`}>
            <div className="request-expiration-heading">
                <span className="request-expiration-icon">
                    {isExpired ? '⌛' : isFulfilled ? '✓' : '⏱'}
                </span>

                <strong>
                    {isExpired
                        ? 'Request expired'
                        : isFulfilled
                            ? 'Request fulfilled'
                            : isCancelled
                                ? 'Request cancelled'
                                : 'Request expiration'}
                </strong>

                {isUrgent && (
                    <span className="badge bg-warning text-dark">
                        Expiring soon
                    </span>
                )}
            </div>

            <div className="request-expiration-details">
                <span>
                    Expires: {formatDateTime(expiresAt)}
                </span>

                {!isFulfilled && !isCancelled && !isExpired && (
                    <span className={deadlinePassed ? 'text-warning' : ''}>
                        {getRemainingText(expiresAt, now)}
                    </span>
                )}
            </div>
        </div>
    )
}

export default RequestExpiration
