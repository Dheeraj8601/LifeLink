
using System.Security.Claims;
using LifeLink.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeLink.Api.Controllers;

[ApiController]
[Route("api/donations")]
[Authorize]
public class DonationsController : ControllerBase
{
    private readonly IDonationService _donationService;

    public DonationsController(IDonationService donationService)
    {
        _donationService = donationService;
    }

    private int? GetCurrentUserId()
    {
        var userIdValue =
            User.FindFirstValue("sub") ??
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(userIdValue, out var userId)
            ? userId
            : null;
    }

    [HttpPost("blood-requests/{bloodRequestId:int}/confirm")]
    [Authorize(Policy = "DonorOnly")]
    public async Task<IActionResult> ConfirmDonationByDonor(
        int bloodRequestId,
        CancellationToken cancellationToken)
    {
        var donorUserId = GetCurrentUserId();

        if (!donorUserId.HasValue)
            return Unauthorized();

        try
        {
            var donationId =
                await _donationService.ConfirmDonationByDonorAsync(
                    bloodRequestId,
                    donorUserId.Value,
                    cancellationToken);

            return StatusCode(StatusCodes.Status201Created, new
            {
                donationId,
                bloodRequestId,
                status = "PendingRequesterConfirmation",
                message = "Your donation confirmation has been submitted. The requester must verify it."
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
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpGet("mine")]
    [Authorize(Policy = "DonorOnly")]
    public async Task<IActionResult> GetMyDonations(
        CancellationToken cancellationToken)
    {
        var donorUserId = GetCurrentUserId();

        if (!donorUserId.HasValue)
            return Unauthorized();

        var donations =
            await _donationService.GetDonationsForDonorAsync(
                donorUserId.Value,
                cancellationToken);

        return Ok(donations);
    }

    [HttpGet("blood-requests/{bloodRequestId:int}")]
    [Authorize(Policy = "RequesterOnly")]
    public async Task<IActionResult> GetDonationsForBloodRequest(
        int bloodRequestId,
        CancellationToken cancellationToken)
    {
        var requesterUserId = GetCurrentUserId();

        if (!requesterUserId.HasValue)
            return Unauthorized();

        try
        {
            var donations =
                await _donationService.GetDonationsForRequesterAsync(
                    bloodRequestId,
                    requesterUserId.Value,
                    cancellationToken);

            return Ok(donations);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    [HttpPatch("{donationId:int}/confirm")]
    [Authorize(Policy = "RequesterOnly")]
    public async Task<IActionResult> ConfirmDonationByRequester(
        int donationId,
        CancellationToken cancellationToken)
    {
        var requesterUserId = GetCurrentUserId();

        if (!requesterUserId.HasValue)
            return Unauthorized();

        try
        {
            var result =
                await _donationService.ConfirmDonationByRequesterAsync(
                    donationId,
                    requesterUserId.Value,
                    cancellationToken);

            return Ok(result);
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

    [HttpPatch("{donationId:int}/dispute")]
    [Authorize(Policy = "RequesterOnly")]
    public async Task<IActionResult> DisputeDonation(
        int donationId,
        CancellationToken cancellationToken)
    {
        var requesterUserId = GetCurrentUserId();

        if (!requesterUserId.HasValue)
            return Unauthorized();

        try
        {
            var result =
                await _donationService.DisputeDonationAsync(
                    donationId,
                    requesterUserId.Value,
                    cancellationToken);

            return Ok(result);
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
