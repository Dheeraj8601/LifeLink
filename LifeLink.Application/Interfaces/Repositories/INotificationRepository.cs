
using LifeLink.Application.DTOs.Notifications;

namespace LifeLink.Application.Interfaces.Repositories;

public interface INotificationRepository
{
    Task AddAsync(
        NotificationCreateRequest notification,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NotificationResponse>> GetByUserIdAsync(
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
