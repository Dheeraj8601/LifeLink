
using System.Text.Json;
using LifeLink.Api.Hubs;
using LifeLink.Application.DTOs.Notifications;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Services;
using Microsoft.AspNetCore.SignalR;

namespace LifeLink.Api.Services;

public class SignalRNotificationService : INotificationService
{
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly INotificationRepository _notificationRepository;

    public SignalRNotificationService(
        IHubContext<NotificationHub> hubContext,
        INotificationRepository notificationRepository)
    {
        _hubContext = hubContext;
        _notificationRepository = notificationRepository;
    }

    public async Task NotifyUserAsync(
        int userId,
        string eventName,
        object payload,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
            throw new ArgumentException("Invalid user ID.");

        if (string.IsNullOrWhiteSpace(eventName))
            throw new ArgumentException("Invalid notification event name.");

        ArgumentNullException.ThrowIfNull(payload);

        var payloadJson = JsonSerializer.Serialize(payload);
        using var document = JsonDocument.Parse(payloadJson);

        var root = document.RootElement;

        var notification = new NotificationCreateRequest
        {
            UserId = userId,
            NotificationType = eventName,
            Title = GetTitle(eventName),
            Message = GetString(root, "Message")
                ?? GetDefaultMessage(eventName),
            BloodRequestId = GetInt(root, "BloodRequestId"),
            ResponseId = GetInt(root, "ResponseId"),
            PayloadJson = payloadJson
        };

        await _notificationRepository.AddAsync(
            notification,
            cancellationToken);

        await _hubContext.Clients
            .Group($"user_{userId}")
            .SendAsync(
                eventName,
                payload,
                cancellationToken);
    }

    private static string GetTitle(string eventName)
    {
        return eventName switch
        {
            "NewBloodRequestResponse" => "New donor response",
            "ResponseAccepted" => "Response accepted",
            "ResponseRejected" => "Response rejected",
            "ResponseWithdrawn" => "Donor withdrew response",
            "NearbyBloodRequest" => "Nearby blood request",
            "DonorInvitationReceived" => "Personal donor invitation",
            "DonorInvitationResponded" => "Donor invitation response",
            "DonorInvitationCancelled" => "Donor invitation cancelled",
            "DonationAwaitingRequesterConfirmation" => "Donation confirmation required",
            "DonationConfirmed" => "Donation confirmed",
            "DonationDisputed" => "Donation confirmation disputed",

            "BloodRequestExpiringSoon" => "Blood request expiring soon",
            "BloodRequestExpired" => "Blood request expired",

            _ => "New notification"
        };
    }

    private static string GetDefaultMessage(string eventName)
    {
        return eventName switch
        {
            "NewBloodRequestResponse" =>
                "A donor has responded to your blood request.",

            "ResponseAccepted" =>
                "Your response to the blood request has been accepted.",

            "ResponseRejected" =>
                "Your response to the blood request has been rejected.",

            "ResponseWithdrawn" =>
                "A donor has withdrawn their response to your blood request.",

            "NearbyBloodRequest" =>
                "A nearby blood request matches your donor profile.",

            "DonorInvitationReceived" =>
                "You have received a personal blood donation invitation.",

            "DonorInvitationResponded" =>
                "A donor has responded to your personal invitation.",

            "DonorInvitationCancelled" =>
                "A personal donation invitation has been cancelled.",

            "DonationAwaitingRequesterConfirmation" =>
                "A donor says the donation took place. Please confirm it.",

            "DonationConfirmed" =>
                "The requester has confirmed your donation.",

            "DonationDisputed" =>
                "The requester has disputed your donation confirmation.",

            "BloodRequestExpiringSoon" =>
                "Your blood request is approaching its expiration deadline.",

            "BloodRequestExpired" =>
                "Your blood request has expired. You can reopen it if you still need donors.",

            _ => "You have received a new notification."
        };
    }

    private static string? GetString(
        JsonElement element,
        string propertyName)
    {
        if (TryGetProperty(element, propertyName, out var property) &&
            property.ValueKind == JsonValueKind.String)
        {
            return property.GetString();
        }

        return null;
    }

    private static int? GetInt(
        JsonElement element,
        string propertyName)
    {
        if (TryGetProperty(element, propertyName, out var property) &&
            property.ValueKind == JsonValueKind.Number &&
            property.TryGetInt32(out var value))
        {
            return value;
        }

        return null;
    }

    private static bool TryGetProperty(
        JsonElement element,
        string propertyName,
        out JsonElement property)
    {
        foreach (var item in element.EnumerateObject())
        {
            if (string.Equals(
                item.Name,
                propertyName,
                StringComparison.OrdinalIgnoreCase))
            {
                property = item.Value;
                return true;
            }
        }

        property = default;
        return false;
    }
}
