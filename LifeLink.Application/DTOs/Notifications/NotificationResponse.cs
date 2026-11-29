
namespace LifeLink.Application.DTOs.Notifications;

public class NotificationResponse
{
    public int Id { get; set; }

    public int? BloodRequestId { get; set; }

    public int? ResponseId { get; set; }

    public string NotificationType { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? PayloadJson { get; set; }
}
