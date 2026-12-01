using System.ComponentModel.DataAnnotations;

namespace LifeLink.Application.DTOs.DonorAgent;

public class DonorAgentMessageRequest
{
    [Required]
    [StringLength(
        1500,
        MinimumLength = 2,
        ErrorMessage = "Message must contain between 2 and 1500 characters.")]
    public string Message { get; set; } = string.Empty;
}