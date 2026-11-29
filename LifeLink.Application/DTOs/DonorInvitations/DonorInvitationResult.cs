namespace LifeLink.Application.DTOs.DonorInvitations;

public class DonorInvitationResult
{
    public int Id { get; set; }

    public int BloodRequestId { get; set; }

    public int DonorProfileId { get; set; }

    public string DonorName { get; set; } = string.Empty;

    public string DonorBloodGroup { get; set; } = string.Empty;

    public string HospitalName { get; set; } = string.Empty;

    public string HospitalAddress { get; set; } = string.Empty;

    public string RequestedBloodGroup { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? RespondedAt { get; set; }

    public DateTime? CancelledAt { get; set; }
}