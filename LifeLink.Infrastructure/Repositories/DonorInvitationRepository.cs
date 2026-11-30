using LifeLink.Application.DTOs.DonorInvitations;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Domain.Entities;
using LifeLink.Infrastructure.Data;
using LifeLink.Infrastructure.Mapping;
using Microsoft.EntityFrameworkCore;

namespace LifeLink.Infrastructure.Repositories;

public class DonorInvitationRepository : IDonorInvitationRepository
{
    private readonly LifeLinkDbContext _context;

    public DonorInvitationRepository(LifeLinkDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
    DonorInvitation invitation,
    CancellationToken cancellationToken = default)
    {
        var entity = DonorInvitationMapper.ToEntity(invitation);

        await _context.DonorInvitations.AddAsync(
            entity,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        invitation.SetId(entity.Id);
    }

    private static void SetGeneratedId(
        DonorInvitation invitation,
        int id)
    {
        // This method intentionally remains empty.
        // The AddAsync implementation below is the preferred version.
    }

    public async Task<bool> ExistsAsync(
        int bloodRequestId,
        int donorProfileId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DonorInvitations.AnyAsync(
            invitation =>
                invitation.BloodRequestId == bloodRequestId &&
                invitation.DonorProfileId == donorProfileId,
            cancellationToken);
    }

    public async Task<DonorInvitation?> GetByIdAsync(
        int invitationId,
        CancellationToken cancellationToken = default)
    {
        var entity = await _context.DonorInvitations
            .AsNoTracking()
            .FirstOrDefaultAsync(
                invitation => invitation.Id == invitationId,
                cancellationToken);

        return entity is null
            ? null
            : DonorInvitationMapper.ToDomain(entity);
    }

    public async Task<DonorInvitation?> GetByIdForUpdateAsync(
        int invitationId,
        CancellationToken cancellationToken = default)
    {
        var entity = await _context.DonorInvitations
            .FromSqlInterpolated($"""
                SELECT *
                FROM dbo.DonorInvitations WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = {invitationId}
                """)
            .AsTracking()
            .FirstOrDefaultAsync(cancellationToken);

        return entity is null
            ? null
            : DonorInvitationMapper.ToDomain(entity);
    }

    public async Task<DonorInvitation?> GetByIdForDonorAsync(
        int invitationId,
        int donorUserId,
        CancellationToken cancellationToken = default)
    {
        var entity = await (
            from invitation in _context.DonorInvitations.AsNoTracking()
            join donor in _context.DonorProfiles
                on invitation.DonorProfileId equals donor.Id
            where invitation.Id == invitationId &&
                  donor.UserId == donorUserId
            select invitation
        ).FirstOrDefaultAsync(cancellationToken);

        return entity is null
            ? null
            : DonorInvitationMapper.ToDomain(entity);
    }

    public async Task<List<DonorInvitationResult>> GetByBloodRequestIdAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from invitation in _context.DonorInvitations.AsNoTracking()
            join donor in _context.DonorProfiles
                on invitation.DonorProfileId equals donor.Id
            join user in _context.Users
                on donor.UserId equals user.Id
            join request in _context.BloodRequests
                on invitation.BloodRequestId equals request.Id
            where invitation.BloodRequestId == bloodRequestId
            orderby invitation.CreatedAt descending
            select new DonorInvitationResult
            {
                Id = invitation.Id,
                BloodRequestId = invitation.BloodRequestId,
                DonorProfileId = invitation.DonorProfileId,
                DonorName = user.FullName,
                DonorBloodGroup = donor.BloodGroup,
                HospitalName = request.HospitalName,
                HospitalAddress = request.HospitalAddress,
                RequestedBloodGroup = request.BloodGroup,
                Status = invitation.Status,
                CreatedAt = invitation.CreatedAt,
                RespondedAt = invitation.RespondedAt,
                CancelledAt = invitation.CancelledAt
            }
        ).ToListAsync(cancellationToken);
    }

    public async Task<List<DonorInvitationResult>> GetByDonorUserIdAsync(
        int donorUserId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from invitation in _context.DonorInvitations.AsNoTracking()
            join donor in _context.DonorProfiles
                on invitation.DonorProfileId equals donor.Id
            join request in _context.BloodRequests
                on invitation.BloodRequestId equals request.Id
            where donor.UserId == donorUserId
            orderby invitation.CreatedAt descending
            select new DonorInvitationResult
            {
                Id = invitation.Id,
                BloodRequestId = invitation.BloodRequestId,
                DonorProfileId = invitation.DonorProfileId,
                HospitalName = request.HospitalName,
                HospitalAddress = request.HospitalAddress,
                RequestedBloodGroup = request.BloodGroup,
                DonorBloodGroup = donor.BloodGroup,
                Status = invitation.Status,
                CreatedAt = invitation.CreatedAt,
                RespondedAt = invitation.RespondedAt,
                CancelledAt = invitation.CancelledAt
            }
        ).ToListAsync(cancellationToken);
    }

    public async Task UpdateAsync(
    DonorInvitation invitation,
    CancellationToken cancellationToken = default)
    {
        var entity = await _context.DonorInvitations
            .FirstOrDefaultAsync(
                item => item.Id == invitation.Id,
                cancellationToken);

        if (entity is null)
        {
            throw new KeyNotFoundException(
                $"Invitation with ID {invitation.Id} was not found.");
        }

        if (invitation.Status == LifeLink.Domain.Enums.DonorInvitationStatus.Accepted)
        {
            var donor = await _context.DonorProfiles
                .FromSqlInterpolated($"""
                SELECT *
                FROM dbo.DonorProfiles WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = {invitation.DonorProfileId}
                """)
                .AsTracking()
                .FirstOrDefaultAsync(cancellationToken);

            if (donor is null)
            {
                throw new KeyNotFoundException(
                    "Donor profile was not found.");
            }

            if (!donor.IsAvailable)
            {
                throw new InvalidOperationException(
                    "You are currently unavailable and cannot accept this invitation.");
            }
        }

        entity.Status = invitation.Status.ToString();
        entity.RespondedAt = invitation.RespondedAt;
        entity.CancelledAt = invitation.CancelledAt;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> CancelPendingInvitationsByBloodRequestIdAsync(int bloodRequestId,CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;

        return await _context.DonorInvitations
            .Where(invitation =>
                invitation.BloodRequestId == bloodRequestId &&
                invitation.Status == "Pending")
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(invitation => invitation.Status, "Cancelled")
                    .SetProperty(invitation => invitation.CancelledAt, nowUtc),
                cancellationToken);
    }

    public async Task<List<int>> GetPendingDonorUserIdsByBloodRequestIdAsync(
    int bloodRequestId,
    CancellationToken cancellationToken = default)
    {
        return await (
            from invitation in _context.DonorInvitations.AsNoTracking()
            join donor in _context.DonorProfiles.AsNoTracking()
                on invitation.DonorProfileId equals donor.Id
            where invitation.BloodRequestId == bloodRequestId &&
                  invitation.Status == "Pending"
            select donor.UserId
        )
        .Distinct()
        .ToListAsync(cancellationToken);
    }
}