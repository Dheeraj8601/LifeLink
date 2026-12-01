
using System.ComponentModel.DataAnnotations;

namespace LifeLink.Application.DTOs.Chatbot;

public class ChatMessageRequest
{
    [Required]
    [StringLength(
        500,
        MinimumLength = 1,
        ErrorMessage = "Message must contain between 1 and 500 characters.")]
    public string Message { get; set; } = string.Empty;
}
