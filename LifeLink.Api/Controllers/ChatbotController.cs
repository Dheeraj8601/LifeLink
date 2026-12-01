
using LifeLink.Application.DTOs.Chatbot;
using LifeLink.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeLink.Api.Controllers;

[ApiController]
[Route("api/chatbot")]
[AllowAnonymous]
public class ChatbotController : ControllerBase
{
    private readonly IChatbotService _chatbotService;

    public ChatbotController(IChatbotService chatbotService)
    {
        _chatbotService = chatbotService;
    }

    // POST: api/chatbot/message
    [HttpPost("message")]
    public IActionResult SendMessage(
        [FromBody] ChatMessageRequest request)
    {
        try
        {
            var response = _chatbotService.GetResponse(request);

            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
            });
        }
    }
}
