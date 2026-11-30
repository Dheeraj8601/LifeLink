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

const invitationEvents = [
    'DonorInvitationReceived',
    'DonorInvitationResponded',
    'DonorInvitationCancelled',
]

const donationEvents = [
    'DonationAwaitingRequesterConfirmation',
    'DonationConfirmed',
    'DonationDisputed',
    'BloodRequestCancelled',
]

export const NotificationProvider = ({ children }) => {
    const [notifications, setNotifications] = useState([])
    const [responseStatusVersion, setResponseStatusVersion] = useState(0)
    const [invitationVersion, setInvitationVersion] = useState(0)
    const [donationVersion, setDonationVersion] = useState(0)
    const [bloodRequestVersion, setBloodRequestVersion] = useState(0)

    const { isAuthenticated } = useAuth()

    const refreshNotifications = useCallback(async () => {
        const data =
            await notificationApiService.getMyNotifications()

        setNotifications(data.map(mapNotification))
    }, [])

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

    const markAsRead = useCallback(async (notificationId) => {
        const notification = notifications.find(
            item => item.id === notificationId
        )

        if (!notification || notification.isRead) {
            return
        }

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

    const markAllAsRead = useCallback(async () => {
        await notificationApiService.markAllAsRead()

        setNotifications(previous =>
            previous.map(item => ({
                ...item,
                isRead: true,
            }))
        )
    }, [])

    useEffect(() => {
        if (!isAuthenticated) {
            setNotifications([])
            setResponseStatusVersion(0)
            setInvitationVersion(0)
            setDonationVersion(0)
            setBloodRequestVersion(0)
            return
        }

        refreshNotifications().catch(error => {
            console.error(
                'Failed to load notifications:',
                error
            )
        })
    }, [isAuthenticated, refreshNotifications])

    useEffect(() => {
        if (!isAuthenticated) {
            return
        }

        const handleIncomingNotification = async (
            eventName,
            payload = {}
        ) => {
            console.log(
                `🔔 ${eventName} notification received:`,
                payload
            )

            try {
                await refreshNotifications()
            } catch (error) {
                console.error(
                    'Failed to refresh notifications:',
                    error
                )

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

            if (
                eventName === 'ResponseAccepted' ||
                eventName === 'ResponseRejected' ||
                eventName === 'ResponseWithdrawn'
            ) {
                setResponseStatusVersion(previous => previous + 1)
            }

            if (invitationEvents.includes(eventName)) {
                setInvitationVersion(previous => previous + 1)
            }

            if (donationEvents.includes(eventName)) {
                setDonationVersion(previous => previous + 1)
            }

            if (
                eventName === 'BloodRequestExpiringSoon' ||
                eventName === 'BloodRequestExpired' ||
                eventName === 'BloodRequestCancelled'
            ) {
                setBloodRequestVersion(previous => previous + 1)
            }
        }

        const eventHandlers = {
            NewBloodRequestResponse: payload =>
                handleIncomingNotification(
                    'NewBloodRequestResponse',
                    payload
                ),

            ResponseAccepted: payload =>
                handleIncomingNotification(
                    'ResponseAccepted',
                    payload
                ),

            ResponseRejected: payload =>
                handleIncomingNotification(
                    'ResponseRejected',
                    payload
                ),

            ResponseWithdrawn: payload =>
                handleIncomingNotification(
                    'ResponseWithdrawn',
                    payload
                ),

            NearbyBloodRequest: payload =>
                handleIncomingNotification(
                    'NearbyBloodRequest',
                    payload
                ),

            DonorInvitationReceived: payload =>
                handleIncomingNotification(
                    'DonorInvitationReceived',
                    payload
                ),

            DonorInvitationResponded: payload =>
                handleIncomingNotification(
                    'DonorInvitationResponded',
                    payload
                ),

            DonorInvitationCancelled: payload =>
                handleIncomingNotification(
                    'DonorInvitationCancelled',
                    payload
                ),

            DonationAwaitingRequesterConfirmation: payload =>
                handleIncomingNotification(
                    'DonationAwaitingRequesterConfirmation',
                    payload
                ),

            DonationConfirmed: payload =>
                handleIncomingNotification(
                    'DonationConfirmed',
                    payload
                ),

            DonationDisputed: payload =>
                handleIncomingNotification(
                    'DonationDisputed',
                    payload
                ),

            BloodRequestExpiringSoon: payload =>
                handleIncomingNotification(
                    'BloodRequestExpiringSoon',
                    payload
                ),

            BloodRequestExpired: payload =>
                handleIncomingNotification(
                    'BloodRequestExpired',
                    payload
                ),

            BloodRequestCancelled: payload =>
                handleIncomingNotification(
                    'BloodRequestCancelled',
                    payload
                ),
        }

        Object.entries(eventHandlers).forEach(([eventName, handler]) => {
            notificationService.on(eventName, handler)
        })

        return () => {
            Object.entries(eventHandlers).forEach(([eventName, handler]) => {
                notificationService.off(eventName, handler)
            })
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
        invitationVersion,
        donationVersion,
        bloodRequestVersion,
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

const getNotificationTitle = (eventName) => {
    const titles = {
        NewBloodRequestResponse: 'New donor response',
        ResponseAccepted: 'Response accepted',
        ResponseRejected: 'Response rejected',
        ResponseWithdrawn: 'Donor withdrew response',
        NearbyBloodRequest: 'Nearby blood request',
        BloodRequestCancelled: 'Blood request cancelled',
        DonorInvitationReceived: 'New blood donation invitation',
        DonorInvitationResponded: 'Donor invitation response',
        DonorInvitationCancelled: 'Donor invitation cancelled',

        DonationAwaitingRequesterConfirmation:
            'Donation confirmation required',
        DonationConfirmed: 'Donation confirmed',
        DonationDisputed: 'Donation confirmation disputed',

        BloodRequestExpiringSoon: 'Blood request expiring soon',
        BloodRequestExpired: 'Blood request expired',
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