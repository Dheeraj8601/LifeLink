
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'

import { useNotifications } from '../context/NotificationContext'
import './NotificationBell.css'

const NotificationBell = () => {
    const [isOpen, setIsOpen] = useState(false)
    const [actionError, setActionError] = useState('')
    const navigate = useNavigate()

    const {
        notifications,
        unreadCount,
        markAsRead,
        markAllAsRead,
    } = useNotifications()

    const handleNotificationClick = async (notification) => {
        setActionError('')

        try {
            await markAsRead(notification.id)
        } catch (error) {
            console.error('Failed to mark notification as read:', error)
            setActionError('Unable to update notification read status.')
            return
        }

        setIsOpen(false)

        if (notification.bloodRequestId) {
            navigate('/dashboard', {
                state: {
                    highlightRequestId: notification.bloodRequestId,
                },
            })
        }
    }

    const handleMarkAllAsRead = async () => {
        setActionError('')

        try {
            await markAllAsRead()
        } catch (error) {
            console.error('Failed to mark all notifications as read:', error)
            setActionError('Unable to mark notifications as read.')
        }
    }

    return (
        <div className="notification-container">
            <button
                type="button"
                className="notification-bell-button"
                onClick={() => setIsOpen(previous => !previous)}
                aria-label={`Notifications. ${unreadCount} unread`}
                aria-expanded={isOpen}
            >
                <span className="notification-bell-icon">🔔</span>

                {unreadCount > 0 && (
                    <span className="notification-badge">
                        {unreadCount > 99 ? '99+' : unreadCount}
                    </span>
                )}
            </button>

            {isOpen && (
                <div className="notification-dropdown">
                    <div className="notification-header">
                        <div>
                            <h5>Notifications</h5>

                            <span className="notification-subtitle">
                                {unreadCount > 0
                                    ? `${unreadCount} unread`
                                    : 'All caught up'}
                            </span>
                        </div>

                        <button
                            type="button"
                            className="notification-close-button"
                            onClick={() => setIsOpen(false)}
                            aria-label="Close notifications"
                        >
                            ×
                        </button>
                    </div>

                    {unreadCount > 0 && (
                        <div className="notification-actions">
                            <button
                                type="button"
                                onClick={handleMarkAllAsRead}
                            >
                                Mark all as read
                            </button>
                        </div>
                    )}

                    {actionError && (
                        <div className="alert alert-danger m-2 py-2">
                            {actionError}
                        </div>
                    )}

                    <div className="notification-list">
                        {notifications.length === 0 ? (
                            <div className="notification-empty">
                                <div className="notification-empty-icon">
                                    🔔
                                </div>

                                <h6>No notifications yet</h6>

                                <p>
                                    We'll notify you when something
                                    important happens.
                                </p>
                            </div>
                        ) : (
                            notifications.map(notification => (
                                <div
                                    key={notification.id}
                                    className={`notification-item ${
                                        notification.isRead
                                            ? 'read'
                                            : 'unread'
                                    }`}
                                >
                                    <button
                                        type="button"
                                        className="notification-content"
                                        onClick={() =>
                                            handleNotificationClick(
                                                notification
                                            )
                                        }
                                    >
                                        <div className="notification-item-icon">
                                            🩸
                                        </div>

                                        <div className="notification-text">
                                            <h6>{notification.title}</h6>

                                            <p>{notification.message}</p>

                                            <span className="notification-time">
                                                {new Date(
                                                    notification.receivedAt
                                                ).toLocaleString([], {
                                                    dateStyle: 'short',
                                                    timeStyle: 'short',
                                                })}
                                            </span>
                                        </div>

                                        {!notification.isRead && (
                                            <span className="unread-dot" />
                                        )}
                                    </button>
                                </div>
                            ))
                        )}
                    </div>
                </div>
            )}
        </div>
    )
}

export default NotificationBell
