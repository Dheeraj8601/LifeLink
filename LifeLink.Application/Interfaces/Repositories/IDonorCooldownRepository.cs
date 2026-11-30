using LifeLink.Domain.Entities;

namespace LifeLink.Application.Interfaces.Repositories;

public interface IDonorCooldownRepository
{
    Task<Donor?> GetByDonorProfileIdForUpdateAsync(
        int donorProfileId,
        CancellationToken cancellationToken = default);

    Task<Donor?> GetByUserIdForUpdateAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task MarkDonationCompletedAsync(
        int donorProfileId,
        DateOnly donationDate,
        CancellationToken cancellationToken = default);

    Task UpdateAvailabilityAsync(
        int donorProfileId,
        bool isAvailable,
        CancellationToken cancellationToken = default);
}