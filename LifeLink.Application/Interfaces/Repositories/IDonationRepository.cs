
using LifeLink.Application.DTOs.Donations;
using LifeLink.Domain.Entities;

namespace LifeLink.Application.Interfaces.Repositories;

public interface IDonationRepository
{
    Task<int?> GetDonorProfileIdByUserIdAsync(
        int donorUserId,
        CancellationToken cancellationToken = default);

    Task<bool> HasAcceptedParticipationAsync(
        int bloodRequestId,
        int donorProfileId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        int bloodRequestId,
        int donorProfileId,
        CancellationToken cancellationToken = default);

    Task<int> GetActiveDonationCountAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default);

    Task<int> GetConfirmedDonationCountAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Donation donation,
        CancellationToken cancellationToken = default);

    Task<Donation?> GetByIdAsync(
        int donationId,
        CancellationToken cancellationToken = default);

    Task<Donation?> GetByIdForUpdateAsync(
        int donationId,
        CancellationToken cancellationToken = default);

    Task<List<DonationResult>> GetByDonorUserIdAsync(
        int donorUserId,
        CancellationToken cancellationToken = default);

    Task<List<DonationResult>> GetByBloodRequestIdAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default);

    Task<int?> GetDonorUserIdByProfileIdAsync(
        int donorProfileId,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Donation donation,
        CancellationToken cancellationToken = default);

    Task<int> CancelPendingDonationsByBloodRequestIdAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default);

    Task<List<int>> GetPendingDonationDonorUserIdsByBloodRequestIdAsync(
    int bloodRequestId,
    CancellationToken cancellationToken = default);
}
