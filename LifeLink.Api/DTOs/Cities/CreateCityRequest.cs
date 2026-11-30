using System.ComponentModel.DataAnnotations;

namespace LifeLink.Api.DTOs.Cities;

public class CreateCityRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string State { get; set; } = string.Empty;
}