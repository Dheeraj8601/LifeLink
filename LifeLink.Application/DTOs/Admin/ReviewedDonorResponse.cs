namespace LifeLink.Application.DTOs.Admin;

public sealed record ReviewedDonorResponse(
    string Name,
    string BloodGroup,
    string Place,
    string Status);
