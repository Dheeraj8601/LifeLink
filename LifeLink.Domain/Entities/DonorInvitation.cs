using LifeLink.Domain.Enums;

namespace LifeLink.Domain.Entities;

public class DonorInvitation
{
    public int Id { get; private set; }

    public int BloodRequestId { get; private set; }

    public int DonorProfileId { get; private set; }

    public DonorInvitationStatus Status { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? RespondedAt { get; private set; }

    public DateTime? CancelledAt { get; private set; }

    private DonorInvitation()
    {
    }

    public DonorInvitation(
        int bloodRequestId,
        int donorProfileId)
    {
        if (bloodRequestId <= 0)
            throw new ArgumentException("Invalid blood request ID.");

        if (donorProfileId <= 0)
            throw new ArgumentException("Invalid donor profile ID.");

        BloodRequestId = bloodRequestId;
        DonorProfileId = donorProfileId;
        Status = DonorInvitationStatus.Pending;
        CreatedAt = DateTime.UtcNow;
    }

    public void Accept()
    {
        EnsurePending();

        Status = DonorInvitationStatus.Accepted;
        RespondedAt = DateTime.UtcNow;
    }

    public void Decline()
    {
        EnsurePending();

        Status = DonorInvitationStatus.Declined;
        RespondedAt = DateTime.UtcNow;
    }

    public void Cancel()
    {
        EnsurePending();

        Status = DonorInvitationStatus.Cancelled;
        CancelledAt = DateTime.UtcNow;
    }

    public static DonorInvitation Reconstitute(
        int id,
        int bloodRequestId,
        int donorProfileId,
        DonorInvitationStatus status,
        DateTime createdAt,
        DateTime? respondedAt,
        DateTime? cancelledAt)
    {
        return new DonorInvitation
        {
            Id = id,
            BloodRequestId = bloodRequestId,
            DonorProfileId = donorProfileId,
            Status = status,
            CreatedAt = createdAt,
            RespondedAt = respondedAt,
            CancelledAt = cancelledAt
        };
    }

    private void EnsurePending()
    {
        if (Status != DonorInvitationStatus.Pending)
        {
            throw new InvalidOperationException(
                "Only pending invitations can change their status.");
        }
    }

    public void SetId(int id)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid invitation ID.");

        Id = id;
    }

}