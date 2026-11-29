
namespace LifeLink.Application.DTOs.Notifications;

public class NotificationCreateRequest
{
    public int UserId { get; set; }

    public int? BloodRequestId { get; set; }

    public int? ResponseId { get; set; }

    public string NotificationType { get; set; } = "General";

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public string? PayloadJson { get; set; }
}
