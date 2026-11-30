using LifeLink.Application.DTOs.DonorInvitations;
using LifeLink.Domain.Entities;

namespace LifeLink.Application.Interfaces.Repositories;

public interface IDonorInvitationRepository
{
    Task AddAsync(
        DonorInvitation invitation,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        int bloodRequestId,
        int donorProfileId,
        CancellationToken cancellationToken = default);

    Task<DonorInvitation?> GetByIdAsync(
        int invitationId,
        CancellationToken cancellationToken = default);

    Task<DonorInvitation?> GetByIdForUpdateAsync(
        int invitationId,
        CancellationToken cancellationToken = default);

    Task<DonorInvitation?> GetByIdForDonorAsync(
        int invitationId,
        int donorUserId,
        CancellationToken cancellationToken = default);

    Task<List<DonorInvitationResult>> GetByBloodRequestIdAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default);

    Task<List<DonorInvitationResult>> GetByDonorUserIdAsync(
        int donorUserId,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        DonorInvitation invitation,
        CancellationToken cancellationToken = default);

    Task<int> CancelPendingInvitationsByBloodRequestIdAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default);

    Task<List<int>> GetPendingDonorUserIdsByBloodRequestIdAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default);
}