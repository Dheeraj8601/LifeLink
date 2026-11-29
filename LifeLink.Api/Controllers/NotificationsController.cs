using System.Security.Claims;
using LifeLink.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeLink.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationQueryService _notificationService;

    public NotificationsController(
        INotificationQueryService notificationService)
    {
        _notificationService = notificationService;
    }

    // GET: api/notifications?pageNumber=1&pageSize=20
    [HttpGet]
    public async Task<IActionResult> GetMyNotifications(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentUserId(out var userId))
            return Unauthorized();

        try
        {
            var notifications =
                await _notificationService.GetMyNotificationsAsync(
                    userId,
                    pageNumber,
                    pageSize,
                    cancellationToken);

            return Ok(notifications);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
            });
        }
    }

    // PATCH: api/notifications/{id}/read
    [HttpPatch("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(
        int id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
            return Unauthorized();

        try
        {
            var updated = await _notificationService.MarkAsReadAsync(
                id,
                userId,
                cancellationToken);

            if (!updated)
            {
                return NotFound(new
                {
                    message = "Notification not found."
                });
            }

            return NoContent();
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
            });
        }
    }

    // PATCH: api/notifications/read-all
    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllAsRead(
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
            return Unauthorized();

        try
        {
            var updatedCount =
                await _notificationService.MarkAllAsReadAsync(
                    userId,
                    cancellationToken);

            return Ok(new
            {
                message = "Notifications marked as read.",
                updatedCount
            });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
            });
        }
    }

    private bool TryGetCurrentUserId(out int userId)
    {
        var userIdValue =
            User.FindFirstValue("sub") ??
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(userIdValue, out userId) && userId > 0;
    }
}