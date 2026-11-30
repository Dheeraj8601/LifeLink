
namespace LifeLink.Application.DTOs.Donations;

public class DonationResult
{
    public int Id { get; set; }

    public int BloodRequestId { get; set; }

    public int DonorProfileId { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime DonorConfirmedAt { get; set; }

    public DateTime? RequesterConfirmedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public string HospitalName { get; set; } = string.Empty;

    public string HospitalAddress { get; set; } = string.Empty;

    public string BloodGroup { get; set; } = string.Empty;

    public int UnitsRequired { get; set; }

    public int ConfirmedUnits { get; set; }
}
