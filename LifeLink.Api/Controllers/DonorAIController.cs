
using System.Security.Claims;
using LifeLink.Application.DTOs.DonorAgent;
using LifeLink.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeLink.Api.Controllers;

[ApiController]
[Route("api/ai/donor-agent")]
[Authorize(Policy = "DonorOnly")]
public class DonorAIController : ControllerBase
{
    private readonly IDonorAgentService _donorAgentService;
    private readonly ILogger<DonorAIController> _logger;

    public DonorAIController(
        IDonorAgentService donorAgentService,
        ILogger<DonorAIController> logger)
    {
        _donorAgentService = donorAgentService;
        _logger = logger;
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue("sub")
                    ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var userId)
            ? userId
            : null;
    }

    [HttpPost("message")]
    public async Task<IActionResult> SendMessage(
        [FromBody] DonorAgentMessageRequest request,
        CancellationToken cancellationToken)
    {
        var donorUserId = GetCurrentUserId();

        if (donorUserId is null)
        {
            return Unauthorized(new
            {
                Message = "Unable to identify the authenticated donor."
            });
        }

        try
        {
            var result = await _donorAgentService.ProcessMessageAsync(
                donorUserId.Value,
                request,
                cancellationToken);

            return Ok(result);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(
                exception,
                "Unable to communicate with the Ollama donor agent provider.");

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    Message = "The AI assistant is currently unavailable. Please try again later."
                });
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                "Donor AI agent request timed out.");

            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new
                {
                    Message = "The AI assistant took too long to respond. Please try again."
                });
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogError(
                exception,
                "Donor AI agent encountered an invalid operation or response.");

            return StatusCode(
                StatusCodes.Status502BadGateway,
                new
                {
                    Message = "The AI assistant could not process the request correctly. Please try again."
                });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                Message = exception.Message
            });
        }
    }
}
