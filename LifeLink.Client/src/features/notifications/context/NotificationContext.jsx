
import {
    createContext,
    useCallback,
    useContext,
    useEffect,
    useState,
} from 'react'

import { useAuth } from '../../authentication/context/AuthContext'
import notificationService from '../../../core/signalr/notificationService'
import notificationApiService from '../services/notificationApiService'

const NotificationContext = createContext(null)

// Convert a persisted API notification into the frontend format.
const mapNotification = (notification) => {
    let payload = {}

    if (notification.payloadJson) {
        try {
            payload = JSON.parse(notification.payloadJson)
        } catch (error) {
            console.error('Invalid notification payload JSON:', error)
        }
    }

    return {
        ...payload,
        id: notification.id,
        type: notification.notificationType,
        title: notification.title,
        message: notification.message,
        bloodRequestId:
            notification.bloodRequestId ??
            payload.bloodRequestId ??
            payload.BloodRequestId,
        responseId:
            notification.responseId ??
            payload.responseId ??
            payload.ResponseId,
        isRead: notification.isRead,
        receivedAt: notification.createdAt,
    }
}

export const NotificationProvider = ({ children }) => {
    const [notifications, setNotifications] = useState([])
    const [responseStatusVersion, setResponseStatusVersion] = useState(0)

    const { isAuthenticated } = useAuth()

    // Load persisted notifications from SQL Server.
    const refreshNotifications = useCallback(async () => {
        const data =
            await notificationApiService.getMyNotifications()

        setNotifications(data.map(mapNotification))
    }, [])

    // Fallback for an event whose persisted notification cannot be loaded.
    const addNotification = useCallback((notification) => {
        const newNotification = {
            id: `temp-${crypto.randomUUID()}`,
            ...notification,
            isRead: false,
            receivedAt: new Date().toISOString(),
        }

        setNotifications(previous => [
            newNotification,
            ...previous,
        ])
    }, [])

    // Mark one notification as read in the database.
    const markAsRead = useCallback(async (notificationId) => {
        const notification = notifications.find(
            item => item.id === notificationId
        )

        if (!notification || notification.isRead) {
            return
        }

        // Temporary notifications have not been persisted yet.
        if (
            typeof notificationId === 'string' &&
            notificationId.startsWith('temp-')
        ) {
            setNotifications(previous =>
                previous.map(item =>
                    item.id === notificationId
                        ? { ...item, isRead: true }
                        : item
                )
            )
            return
        }

        await notificationApiService.markAsRead(notificationId)

        setNotifications(previous =>
            previous.map(item =>
                item.id === notificationId
                    ? { ...item, isRead: true }
                    : item
            )
        )
    }, [notifications])

    // Mark all persisted notifications as read.
    const markAllAsRead = useCallback(async () => {
        await notificationApiService.markAllAsRead()

        setNotifications(previous =>
            previous.map(item => ({
                ...item,
                isRead: true,
            }))
        )
    }, [])

    // Load notifications when authentication becomes available.
    useEffect(() => {
        if (!isAuthenticated) {
            setNotifications([])
            setResponseStatusVersion(0)
            return
        }

        refreshNotifications().catch(error => {
            console.error(
                'Failed to load notifications:',
                error
            )
        })
    }, [isAuthenticated, refreshNotifications])

    // Listen for real-time SignalR notifications.
    useEffect(() => {
        if (!isAuthenticated) {
            return
        }

        const handleIncomingNotification = async (
            eventName,
            payload
        ) => {
            console.log(
                `🔔 ${eventName} notification received:`,
                payload
            )

            try {
                // The backend persists the notification before
                // sending the SignalR event.
                await refreshNotifications()
            } catch (error) {
                console.error(
                    'Failed to refresh notifications:',
                    error
                )

                // Keep the real-time notification visible as a fallback.
                addNotification({
                    type: eventName,
                    title: getNotificationTitle(eventName),
                    message:
                        payload.message ??
                        payload.Message ??
                        'You have received a new notification.',
                    bloodRequestId:
                        payload.bloodRequestId ??
                        payload.BloodRequestId,
                    responseId:
                        payload.responseId ??
                        payload.ResponseId,
                })
            }

            // Refresh donor response data when its status changes.
            if (
                eventName === 'ResponseAccepted' ||
                eventName === 'ResponseRejected' ||
                eventName === 'ResponseWithdrawn'
            ) {
                setResponseStatusVersion(previous => previous + 1)
            }
        }

        // SignalR event handlers.
        const handleNewBloodRequestResponse = payload =>
            handleIncomingNotification(
                'NewBloodRequestResponse',
                payload
            )

        const handleResponseAccepted = payload =>
            handleIncomingNotification(
                'ResponseAccepted',
                payload
            )

        const handleResponseRejected = payload =>
            handleIncomingNotification(
                'ResponseRejected',
                payload
            )

        const handleResponseWithdrawn = payload =>
            handleIncomingNotification(
                'ResponseWithdrawn',
                payload
            )

        const handleNearbyBloodRequest = payload =>
            handleIncomingNotification(
                'NearbyBloodRequest',
                payload
            )

        // Register SignalR handlers.
        notificationService.on(
            'NewBloodRequestResponse',
            handleNewBloodRequestResponse
        )

        notificationService.on(
            'ResponseAccepted',
            handleResponseAccepted
        )

        notificationService.on(
            'ResponseRejected',
            handleResponseRejected
        )

        notificationService.on(
            'ResponseWithdrawn',
            handleResponseWithdrawn
        )

        notificationService.on(
            'NearbyBloodRequest',
            handleNearbyBloodRequest
        )

        // Remove all handlers when the component unmounts.
        return () => {
            notificationService.off(
                'NewBloodRequestResponse',
                handleNewBloodRequestResponse
            )

            notificationService.off(
                'ResponseAccepted',
                handleResponseAccepted
            )

            notificationService.off(
                'ResponseRejected',
                handleResponseRejected
            )

            notificationService.off(
                'ResponseWithdrawn',
                handleResponseWithdrawn
            )

            notificationService.off(
                'NearbyBloodRequest',
                handleNearbyBloodRequest
            )
        }
    }, [
        isAuthenticated,
        refreshNotifications,
        addNotification,
    ])

    const unreadCount = notifications.filter(
        notification => !notification.isRead
    ).length

    const value = {
        notifications,
        unreadCount,
        responseStatusVersion,
        refreshNotifications,
        addNotification,
        markAsRead,
        markAllAsRead,
    }

    return (
        <NotificationContext.Provider value={value}>
            {children}
        </NotificationContext.Provider>
    )
}

// Notification titles.
const getNotificationTitle = (eventName) => {
    const titles = {
        NewBloodRequestResponse: 'New donor response',
        ResponseAccepted: 'Response accepted',
        ResponseRejected: 'Response rejected',
        ResponseWithdrawn: 'Donor withdrew response',
        NearbyBloodRequest: 'Nearby blood request',
    }

    return titles[eventName] ?? 'New notification'
}

export const useNotifications = () => {
    const context = useContext(NotificationContext)

    if (!context) {
        throw new Error(
            'useNotifications must be used inside NotificationProvider'
        )
    }

    return context
}
