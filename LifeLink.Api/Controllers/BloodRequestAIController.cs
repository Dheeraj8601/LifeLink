
using LifeLink.Application.DTOs.AI;
using LifeLink.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeLink.Api.Controllers;

[ApiController]
[Route("api/ai/blood-requests")]
[Authorize(Policy = "RequesterOnly")]
public class BloodRequestAIController : ControllerBase
{
    private readonly IBloodRequestAIService _bloodRequestAIService;
    private readonly ILogger<BloodRequestAIController> _logger;

    public BloodRequestAIController(
        IBloodRequestAIService bloodRequestAIService,
        ILogger<BloodRequestAIController> logger)
    {
        _bloodRequestAIService = bloodRequestAIService;
        _logger = logger;
    }

    [HttpPost("extract")]
    public async Task<IActionResult> ExtractBloodRequest(
        [FromBody] ExtractBloodRequestRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _bloodRequestAIService
                .ExtractBloodRequestAsync(
                    request,
                    cancellationToken);

            return Ok(result);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(
                exception,
                "Unable to communicate with the AI provider.");

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    message = "The AI service is currently unavailable. Please try again later."
                });
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                "AI blood request extraction timed out.");

            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new
                {
                    message = "The AI service took too long to respond. Please try again."
                });
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogError(
                exception,
                "AI provider returned an invalid extraction response.");

            return StatusCode(
                StatusCodes.Status502BadGateway,
                new
                {
                    message = "The AI service returned an invalid response. Please try again."
                });
        }
    }
}
