
using LifeLink.Application.DTOs.Donations;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Domain.Entities;
using LifeLink.Infrastructure.Data;
using LifeLink.Infrastructure.Mapping;
using Microsoft.EntityFrameworkCore;

namespace LifeLink.Infrastructure.Repositories;

public class DonationRepository : IDonationRepository
{
    private readonly LifeLinkDbContext _context;

    public DonationRepository(LifeLinkDbContext context)
    {
        _context = context;
    }

    public async Task<int?> GetDonorProfileIdByUserIdAsync(
        int donorUserId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DonorProfiles
            .Where(donor => donor.UserId == donorUserId)
            .Select(donor => (int?)donor.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> HasAcceptedParticipationAsync(
        int bloodRequestId,
        int donorProfileId,
        CancellationToken cancellationToken = default)
    {
        var hasAcceptedResponse = await _context.RequestResponses
            .AnyAsync(response =>
                response.BloodRequestId == bloodRequestId &&
                response.DonorId == donorProfileId &&
                response.Status == "Accepted",
                cancellationToken);

        if (hasAcceptedResponse)
            return true;

        return await _context.DonorInvitations
            .AnyAsync(invitation =>
                invitation.BloodRequestId == bloodRequestId &&
                invitation.DonorProfileId == donorProfileId &&
                invitation.Status == "Accepted",
                cancellationToken);
    }

    public async Task<bool> ExistsAsync(
        int bloodRequestId,
        int donorProfileId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Donations
            .AnyAsync(donation =>
                donation.BloodRequestId == bloodRequestId &&
                donation.DonorProfileId == donorProfileId,
                cancellationToken);
    }

    public async Task<int> GetActiveDonationCountAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Donations
            .CountAsync(donation =>
                donation.BloodRequestId == bloodRequestId &&
                (donation.Status == "PendingRequesterConfirmation" ||
                 donation.Status == "Confirmed"),
                cancellationToken);
    }

    public async Task<int> GetConfirmedDonationCountAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Donations
            .CountAsync(donation =>
                donation.BloodRequestId == bloodRequestId &&
                donation.Status == "Confirmed",
                cancellationToken);
    }

    public async Task AddAsync(
        Donation donation,
        CancellationToken cancellationToken = default)
    {
        var entity = DonationMapper.ToEntity(donation);

        await _context.Donations.AddAsync(
            entity,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        donation.SetId(entity.Id);
    }

    public async Task<Donation?> GetByIdAsync(
        int donationId,
        CancellationToken cancellationToken = default)
    {
        var entity = await _context.Donations
            .AsNoTracking()
            .FirstOrDefaultAsync(
                donation => donation.Id == donationId,
                cancellationToken);

        return entity is null
            ? null
            : DonationMapper.ToDomain(entity);
    }

    public async Task<Donation?> GetByIdForUpdateAsync(
        int donationId,
        CancellationToken cancellationToken = default)
    {
        var entity = await _context.Donations
            .FromSqlInterpolated($"""
                SELECT *
                FROM dbo.Donations WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = {donationId}
                """)
            .AsTracking()
            .FirstOrDefaultAsync(cancellationToken);

        return entity is null
            ? null
            : DonationMapper.ToDomain(entity);
    }

    public async Task<List<DonationResult>> GetByDonorUserIdAsync(
        int donorUserId,
        CancellationToken cancellationToken = default)
    {
        var results = await (
            from donation in _context.Donations.AsNoTracking()
            join donor in _context.DonorProfiles.AsNoTracking()
                on donation.DonorProfileId equals donor.Id
            join request in _context.BloodRequests.AsNoTracking()
                on donation.BloodRequestId equals request.Id
            where donor.UserId == donorUserId
            orderby donation.CreatedAt descending
            select new DonationResult
            {
                Id = donation.Id,
                BloodRequestId = donation.BloodRequestId,
                DonorProfileId = donation.DonorProfileId,
                Status = donation.Status,
                DonorConfirmedAt = donation.DonorConfirmedAt,
                RequesterConfirmedAt = donation.RequesterConfirmedAt,
                CreatedAt = donation.CreatedAt,
                HospitalName = request.HospitalName,
                HospitalAddress = request.HospitalAddress,
                BloodGroup = request.BloodGroup,
                UnitsRequired = request.UnitsRequired
            })
            .ToListAsync(cancellationToken);

        foreach (var result in results)
        {
            result.ConfirmedUnits =
                await GetConfirmedDonationCountAsync(
                    result.BloodRequestId,
                    cancellationToken);
        }

        return results;
    }

    public async Task<List<DonationResult>> GetByBloodRequestIdAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default)
    {
        var confirmedUnits =
            await GetConfirmedDonationCountAsync(
                bloodRequestId,
                cancellationToken);

        return await (
            from donation in _context.Donations.AsNoTracking()
            join donor in _context.DonorProfiles.AsNoTracking()
                on donation.DonorProfileId equals donor.Id
            join user in _context.Users.AsNoTracking()
                on donor.UserId equals user.Id
            join request in _context.BloodRequests.AsNoTracking()
                on donation.BloodRequestId equals request.Id
            where donation.BloodRequestId == bloodRequestId
            orderby donation.CreatedAt descending
            select new DonationResult
            {
                Id = donation.Id,
                BloodRequestId = donation.BloodRequestId,
                DonorProfileId = donation.DonorProfileId,
                Status = donation.Status,
                DonorConfirmedAt = donation.DonorConfirmedAt,
                RequesterConfirmedAt = donation.RequesterConfirmedAt,
                CreatedAt = donation.CreatedAt,
                HospitalName = request.HospitalName,
                HospitalAddress = request.HospitalAddress,
                BloodGroup = request.BloodGroup,
                UnitsRequired = request.UnitsRequired,
                ConfirmedUnits = confirmedUnits
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<int?> GetDonorUserIdByProfileIdAsync(
        int donorProfileId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DonorProfiles
            .Where(donor => donor.Id == donorProfileId)
            .Select(donor => (int?)donor.UserId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        Donation donation,
        CancellationToken cancellationToken = default)
    {
        var entity = await _context.Donations
            .FirstOrDefaultAsync(
                item => item.Id == donation.Id,
                cancellationToken);

        if (entity is null)
        {
            throw new KeyNotFoundException(
                $"Donation with ID {donation.Id} was not found.");
        }

        entity.Status = donation.Status.ToString();
        entity.RequesterConfirmedAt = donation.RequesterConfirmedAt;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> CancelPendingDonationsByBloodRequestIdAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Donations
            .Where(donation =>
                donation.BloodRequestId == bloodRequestId &&
                donation.Status == "PendingRequesterConfirmation")
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        donation => donation.Status,
                        "Cancelled"),
                cancellationToken);
    }

    public async Task<List<int>> GetPendingDonationDonorUserIdsByBloodRequestIdAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from donation in _context.Donations.AsNoTracking()
            join donor in _context.DonorProfiles.AsNoTracking()
                on donation.DonorProfileId equals donor.Id
            where donation.BloodRequestId == bloodRequestId &&
                  donation.Status == "PendingRequesterConfirmation"
            select donor.UserId
        )
        .Distinct()
        .ToListAsync(cancellationToken);
    }
}
