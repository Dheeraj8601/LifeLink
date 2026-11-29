using System.ComponentModel.DataAnnotations;

namespace LifeLink.Application.DTOs.DonorInvitations;

public class RespondToInvitationRequest
{
    [Required]
    [RegularExpression(
        "^(Accepted|Declined)$",
        ErrorMessage = "Status must be Accepted or Declined.")]
    public string Status { get; set; } = string.Empty;
}