using LifeLink.Application.DTOs.Notifications;

namespace LifeLink.Application.Interfaces.Services;

public interface INotificationQueryService
{
    Task<IReadOnlyList<NotificationResponse>> GetMyNotificationsAsync(
        int userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<bool> MarkAsReadAsync(
        int notificationId,
        int userId,
        CancellationToken cancellationToken = default);

    Task<int> MarkAllAsReadAsync(
        int userId,
        CancellationToken cancellationToken = default);
}