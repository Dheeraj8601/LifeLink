using LifeLink.Application.DTOs.Notifications;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Services;

namespace LifeLink.Application.Services;

public class NotificationQueryService : INotificationQueryService
{
    private readonly INotificationRepository _notificationRepository;

    public NotificationQueryService(
        INotificationRepository notificationRepository)
    {
        _notificationRepository = notificationRepository;
    }

    public async Task<IReadOnlyList<NotificationResponse>>
        GetMyNotificationsAsync(
            int userId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
            throw new ArgumentException("Invalid user ID.");

        if (pageNumber <= 0)
            throw new ArgumentException("Page number must be greater than zero.");

        if (pageSize <= 0 || pageSize > 100)
            throw new ArgumentException(
                "Page size must be between 1 and 100.");

        return await _notificationRepository.GetByUserIdAsync(
            userId,
            pageNumber,
            pageSize,
            cancellationToken);
    }

    public async Task<bool> MarkAsReadAsync(
        int notificationId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        if (notificationId <= 0)
            throw new ArgumentException("Invalid notification ID.");

        if (userId <= 0)
            throw new ArgumentException("Invalid user ID.");

        return await _notificationRepository.MarkAsReadAsync(
            notificationId,
            userId,
            cancellationToken);
    }

    public async Task<int> MarkAllAsReadAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
            throw new ArgumentException("Invalid user ID.");

        return await _notificationRepository.MarkAllAsReadAsync(
            userId,
            cancellationToken);
    }
}