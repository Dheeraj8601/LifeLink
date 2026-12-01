using System.ComponentModel.DataAnnotations;

namespace LifeLink.Application.DTOs.AI;

public class ExtractBloodRequestRequest
{
    [Required]
    [StringLength(
        2000,
        MinimumLength = 10,
        ErrorMessage = "Description must contain between 10 and 2000 characters.")]
    public string Description { get; set; } = string.Empty;
}