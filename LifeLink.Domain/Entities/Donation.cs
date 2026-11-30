
using LifeLink.Domain.Enums;

namespace LifeLink.Domain.Entities;

public class Donation
{
    public int Id { get; private set; }

    public int BloodRequestId { get; private set; }

    public int DonorProfileId { get; private set; }

    public DonationStatus Status { get; private set; }

    public DateTime DonorConfirmedAt { get; private set; }

    public DateTime? RequesterConfirmedAt { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private Donation()
    {
    }

    public Donation(int bloodRequestId, int donorProfileId)
    {
        if (bloodRequestId <= 0)
            throw new ArgumentException("Invalid blood request ID.");

        if (donorProfileId <= 0)
            throw new ArgumentException("Invalid donor profile ID.");

        BloodRequestId = bloodRequestId;
        DonorProfileId = donorProfileId;

        Status = DonationStatus.PendingRequesterConfirmation;

        DonorConfirmedAt = DateTime.UtcNow;
        CreatedAt = DateTime.UtcNow;
    }

    public void ConfirmByRequester()
    {
        EnsurePendingConfirmation();

        Status = DonationStatus.Confirmed;
        RequesterConfirmedAt = DateTime.UtcNow;
    }

    public void DisputeByRequester()
    {
        EnsurePendingConfirmation();

        Status = DonationStatus.Disputed;
        RequesterConfirmedAt = DateTime.UtcNow;
    }

    public static Donation Reconstitute(
        int id,
        int bloodRequestId,
        int donorProfileId,
        DonationStatus status,
        DateTime donorConfirmedAt,
        DateTime? requesterConfirmedAt,
        DateTime createdAt)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid donation ID.");

        if (bloodRequestId <= 0)
            throw new ArgumentException("Invalid blood request ID.");

        if (donorProfileId <= 0)
            throw new ArgumentException("Invalid donor profile ID.");

        if (!Enum.IsDefined(status))
            throw new ArgumentException("Invalid donation status.");

        return new Donation
        {
            Id = id,
            BloodRequestId = bloodRequestId,
            DonorProfileId = donorProfileId,
            Status = status,
            DonorConfirmedAt = donorConfirmedAt,
            RequesterConfirmedAt = requesterConfirmedAt,
            CreatedAt = createdAt
        };
    }

    public void SetId(int id)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid donation ID.");

        Id = id;
    }

    private void EnsurePendingConfirmation()
    {
        if (Status != DonationStatus.PendingRequesterConfirmation)
        {
            throw new InvalidOperationException(
                $"This donation cannot be confirmed or disputed. Current status: {Status}.");
        }
    }

    public void CancelDueToRequestClosure()
    {
        EnsurePendingConfirmation();

        Status = DonationStatus.Cancelled;
    }
}
