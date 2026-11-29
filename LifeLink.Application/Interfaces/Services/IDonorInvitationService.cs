using LifeLink.Application.DTOs.DonorInvitations;

namespace LifeLink.Application.Interfaces.Services;

public interface IDonorInvitationService
{
    Task<int> CreateInvitationAsync(
        int bloodRequestId,
        int donorProfileId,
        int requesterUserId,
        double radiusKm = 20,
        CancellationToken cancellationToken = default);

    Task<List<DonorInvitationResult>> GetInvitationsForRequesterAsync(
        int bloodRequestId,
        int requesterUserId,
        CancellationToken cancellationToken = default);

    Task<List<DonorInvitationResult>> GetInvitationsForDonorAsync(
        int donorUserId,
        CancellationToken cancellationToken = default);

    Task RespondToInvitationAsync(
        int invitationId,
        int donorUserId,
        bool accept,
        CancellationToken cancellationToken = default);

    Task CancelInvitationAsync(
        int invitationId,
        int requesterUserId,
        CancellationToken cancellationToken = default);
}