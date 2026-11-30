
using LifeLink.Domain.Enums;

namespace LifeLink.Domain.Entities;

public class BloodRequest
{
    public int Id { get; set; }

    public int RequesterId { get; set; }

    public int CityId { get; set; }

    public string BloodGroup { get; set; } = string.Empty;

    public string HospitalName { get; set; } = string.Empty;

    public string HospitalAddress { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    public int UnitsRequired { get; set; }

    public RequestUrgency Urgency { get; set; } = RequestUrgency.Normal;

    public BloodRequestStatus Status { get; set; } = BloodRequestStatus.Open;

    public DateTime CreatedAt { get; set; }

    // Expiration lifecycle properties
    public DateTime ExpiresAt { get; set; }

    public DateTime? ReopenedAt { get; set; }

    public int ReopenCount { get; set; }

    public DateTime? ExpirationReminderSentAt { get; set; }

    public bool IsExpired(DateTime utcNow)
    {
        return (Status == BloodRequestStatus.Open ||
                Status == BloodRequestStatus.PartiallyFulfilled)
               && ExpiresAt <= utcNow;
    }

    public void Expire(DateTime utcNow)
    {
        if (Status != BloodRequestStatus.Open &&
            Status != BloodRequestStatus.PartiallyFulfilled)
        {
            throw new InvalidOperationException(
                $"A request with status {Status} cannot expire.");
        }

        if (ExpiresAt > utcNow)
        {
            throw new InvalidOperationException(
                "This blood request has not reached its expiration time.");
        }

        Status = BloodRequestStatus.Expired;
    }

    public void Reopen(
    DateTime utcNow,
    TimeSpan expirationDuration,
    bool hasConfirmedUnits)
    {
        if (Status != BloodRequestStatus.Expired)
        {
            throw new InvalidOperationException(
                "Only expired blood requests can be reopened.");
        }

        if (expirationDuration <= TimeSpan.Zero)
        {
            throw new ArgumentException(
                "Expiration duration must be greater than zero.",
                nameof(expirationDuration));
        }

        Status = hasConfirmedUnits
            ? BloodRequestStatus.PartiallyFulfilled
            : BloodRequestStatus.Open;

        ExpiresAt = utcNow.Add(expirationDuration);
        ReopenedAt = utcNow;
        ReopenCount++;

        // A reopened request begins a new reminder lifecycle.
        ExpirationReminderSentAt = null;
    }

    private bool HasConfirmedUnits()
    {
        // The domain entity does not own donation records.
        // The service/repository will establish the confirmed-unit
        // state before reopening a partially fulfilled request.
        return Status == BloodRequestStatus.Expired &&
               ReopenCount > 0;
    }

    public void UpdateStatus(BloodRequestStatus newStatus)
    {
        bool isValidTransition = (Status, newStatus) switch
        {
            (BloodRequestStatus.Open,
                BloodRequestStatus.PartiallyFulfilled) => true,

            (BloodRequestStatus.Open,
                BloodRequestStatus.Fulfilled) => true,

            (BloodRequestStatus.Open,
                BloodRequestStatus.Cancelled) => true,

            (BloodRequestStatus.Open,
                BloodRequestStatus.Expired) => true,

            (BloodRequestStatus.PartiallyFulfilled,
                BloodRequestStatus.Fulfilled) => true,

            (BloodRequestStatus.PartiallyFulfilled,
                BloodRequestStatus.Cancelled) => true,

            (BloodRequestStatus.PartiallyFulfilled,
                BloodRequestStatus.Expired) => true,

            _ => false
        };

        if (!isValidTransition)
        {
            throw new InvalidOperationException(
                $"Cannot change request status from {Status} to {newStatus}.");
        }

        Status = newStatus;
    }
}
