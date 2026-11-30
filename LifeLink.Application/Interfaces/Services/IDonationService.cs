
using LifeLink.Application.DTOs.Donations;

namespace LifeLink.Application.Interfaces.Services;

public interface IDonationService
{
    Task<int> ConfirmDonationByDonorAsync(
        int bloodRequestId,
        int donorUserId,
        CancellationToken cancellationToken = default);

    Task<DonationConfirmationResult> ConfirmDonationByRequesterAsync(
        int donationId,
        int requesterUserId,
        CancellationToken cancellationToken = default);

    Task<DonationConfirmationResult> DisputeDonationAsync(
        int donationId,
        int requesterUserId,
        CancellationToken cancellationToken = default);

    Task<List<DonationResult>> GetDonationsForDonorAsync(
        int donorUserId,
        CancellationToken cancellationToken = default);

    Task<List<DonationResult>> GetDonationsForRequesterAsync(
        int bloodRequestId,
        int requesterUserId,
        CancellationToken cancellationToken = default);
}
