
namespace LifeLink.Application.DTOs.Donations;

public class DonationConfirmationResult
{
    public int DonationId { get; set; }

    public int BloodRequestId { get; set; }

    public string DonationStatus { get; set; } = string.Empty;

    public int ConfirmedUnits { get; set; }

    public int UnitsRequired { get; set; }

    public string BloodRequestStatus { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}
