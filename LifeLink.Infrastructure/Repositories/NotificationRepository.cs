
using LifeLink.Application.DTOs.Notifications;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Infrastructure.Data;
using LifeLink.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace LifeLink.Infrastructure.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly LifeLinkDbContext _context;

    public NotificationRepository(LifeLinkDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        NotificationCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        var notification = new Notification
        {
            UserId = request.UserId,
            BloodRequestId = request.BloodRequestId,
            ResponseId = request.ResponseId,
            NotificationType = request.NotificationType,
            Title = request.Title,
            Message = request.Message,
            PayloadJson = request.PayloadJson,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        await _context.Notifications.AddAsync(
            notification,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NotificationResponse>> GetByUserIdAsync(
        int userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .AsNoTracking()
            .Where(notification => notification.UserId == userId)
            .OrderByDescending(notification => notification.CreatedAt)
            .ThenByDescending(notification => notification.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(notification => new NotificationResponse
            {
                Id = notification.Id,
                BloodRequestId = notification.BloodRequestId,
                ResponseId = notification.ResponseId,
                NotificationType = notification.NotificationType,
                Title = notification.Title,
                Message = notification.Message,
                IsRead = notification.IsRead,
                CreatedAt = notification.CreatedAt,
                PayloadJson = notification.PayloadJson
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> MarkAsReadAsync(
        int notificationId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(
                item => item.Id == notificationId &&
                        item.UserId == userId,
                cancellationToken);

        if (notification is null)
            return false;

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    public async Task<int> MarkAllAsReadAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .Where(notification =>
                notification.UserId == userId &&
                !notification.IsRead)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    notification => notification.IsRead,
                    true),
                cancellationToken);
    }
}
