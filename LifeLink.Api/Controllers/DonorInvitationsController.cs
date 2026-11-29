using System.Security.Claims;
using LifeLink.Application.DTOs.DonorInvitations;
using LifeLink.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeLink.Api.Controllers;

[ApiController]
[Route("api")]
public class DonorInvitationsController : ControllerBase
{
    private readonly IDonorInvitationService _invitationService;

    public DonorInvitationsController(
        IDonorInvitationService invitationService)
    {
        _invitationService = invitationService;
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue("sub")
                    ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var userId)
            ? userId
            : null;
    }

    // Requester: Invite a specific donor.
    [HttpPost("blood-requests/{id:int}/invitations/{donorProfileId:int}")]
    [Authorize(Policy = "RequesterOnly")]
    public async Task<IActionResult> CreateInvitation(
        int id,
        int donorProfileId,
        [FromQuery] double radiusKm = 20,
        CancellationToken cancellationToken = default)
    {
        var requesterId = GetCurrentUserId();

        if (requesterId is null)
            return Unauthorized();

        try
        {
            var invitationId = await _invitationService.CreateInvitationAsync(
                id,
                donorProfileId,
                requesterId.Value,
                radiusKm,
                cancellationToken);

            return StatusCode(StatusCodes.Status201Created, new
            {
                invitationId,
                bloodRequestId = id,
                donorProfileId,
                status = "Pending",
                message = "Donor invitation sent successfully."
            });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (UnauthorizedAccessException exception)
        {
            return Forbid();
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    // Requester: View invitations for own blood request.
    [HttpGet("blood-requests/{id:int}/invitations")]
    [Authorize(Policy = "RequesterOnly")]
    public async Task<IActionResult> GetRequestInvitations(
        int id,
        CancellationToken cancellationToken)
    {
        var requesterId = GetCurrentUserId();

        if (requesterId is null)
            return Unauthorized();

        try
        {
            var invitations =
                await _invitationService.GetInvitationsForRequesterAsync(
                    id,
                    requesterId.Value,
                    cancellationToken);

            return Ok(invitations);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    // Donor: View received invitations.
    [HttpGet("donor-invitations/my-invitations")]
    [Authorize(Policy = "DonorOnly")]
    public async Task<IActionResult> GetMyInvitations(
        CancellationToken cancellationToken)
    {
        var donorUserId = GetCurrentUserId();

        if (donorUserId is null)
            return Unauthorized();

        var invitations =
            await _invitationService.GetInvitationsForDonorAsync(
                donorUserId.Value,
                cancellationToken);

        return Ok(invitations);
    }

    // Donor: Accept or decline an invitation.
    [HttpPatch("donor-invitations/{id:int}/respond")]
    [Authorize(Policy = "DonorOnly")]
    public async Task<IActionResult> RespondToInvitation(
        int id,
        [FromBody] RespondToInvitationRequest request,
        CancellationToken cancellationToken)
    {
        var donorUserId = GetCurrentUserId();

        if (donorUserId is null)
            return Unauthorized();

        var accept = request.Status.Equals(
            "Accepted",
            StringComparison.OrdinalIgnoreCase);

        try
        {
            await _invitationService.RespondToInvitationAsync(
                id,
                donorUserId.Value,
                accept,
                cancellationToken);

            return Ok(new
            {
                invitationId = id,
                status = accept ? "Accepted" : "Declined",
                message = "Invitation response submitted successfully."
            });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    // Requester: Cancel a pending invitation.
    [HttpDelete("donor-invitations/{id:int}")]
    [Authorize(Policy = "RequesterOnly")]
    public async Task<IActionResult> CancelInvitation(
        int id,
        CancellationToken cancellationToken)
    {
        var requesterId = GetCurrentUserId();

        if (requesterId is null)
            return Unauthorized();

        try
        {
            await _invitationService.CancelInvitationAsync(
                id,
                requesterId.Value,
                cancellationToken);

            return Ok(new
            {
                invitationId = id,
                status = "Cancelled",
                message = "Invitation cancelled successfully."
            });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }
}