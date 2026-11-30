using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Domain.Entities;
using LifeLink.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LifeLink.Infrastructure.Repositories;

public class DonorCooldownRepository : IDonorCooldownRepository
{
    private readonly LifeLinkDbContext _context;

    public DonorCooldownRepository(LifeLinkDbContext context)
    {
        _context = context;
    }

    public async Task<Donor?> GetByDonorProfileIdForUpdateAsync(
        int donorProfileId,
        CancellationToken cancellationToken = default)
    {
        var profile = await _context.DonorProfiles
            .FromSqlInterpolated($"""
                SELECT *
                FROM dbo.DonorProfiles WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = {donorProfileId}
                """)
            .AsTracking()
            .Include(d => d.City)
            .FirstOrDefaultAsync(cancellationToken);

        return profile is null ? null : MapToDomain(profile);
    }

    public async Task<Donor?> GetByUserIdForUpdateAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var profile = await _context.DonorProfiles
            .FromSqlInterpolated($"""
                SELECT *
                FROM dbo.DonorProfiles WITH (UPDLOCK, HOLDLOCK)
                WHERE UserId = {userId}
                """)
            .AsTracking()
            .Include(d => d.City)
            .FirstOrDefaultAsync(cancellationToken);

        return profile is null ? null : MapToDomain(profile);
    }

    public async Task MarkDonationCompletedAsync(
        int donorProfileId,
        DateOnly donationDate,
        CancellationToken cancellationToken = default)
    {
        var profile = await _context.DonorProfiles
            .FromSqlInterpolated($"""
                SELECT *
                FROM dbo.DonorProfiles WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = {donorProfileId}
                """)
            .AsTracking()
            .FirstOrDefaultAsync(cancellationToken);

        if (profile is null)
        {
            throw new KeyNotFoundException(
                $"Donor profile {donorProfileId} was not found.");
        }

        profile.LastDonationDate = donationDate;
        profile.IsAvailable = false;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAvailabilityAsync(
        int donorProfileId,
        bool isAvailable,
        CancellationToken cancellationToken = default)
    {
        var profile = await _context.DonorProfiles
            .FirstOrDefaultAsync(
                d => d.Id == donorProfileId,
                cancellationToken);

        if (profile is null)
        {
            throw new KeyNotFoundException(
                $"Donor profile {donorProfileId} was not found.");
        }

        profile.IsAvailable = isAvailable;

        await _context.SaveChangesAsync(cancellationToken);
    }

    private static Donor MapToDomain(
        LifeLink.Infrastructure.Data.Entities.DonorProfile profile)
    {
        return new Donor
        {
            Id = profile.Id,
            UserId = profile.UserId,
            CityId = profile.CityId,
            CityName = profile.City?.Name ?? string.Empty,
            CityState = profile.City?.State ?? string.Empty,
            BloodGroup = profile.BloodGroup,
            Latitude = profile.Latitude,
            Longitude = profile.Longitude,
            IsAvailable = profile.IsAvailable,
            IsVerified = profile.IsVerified,
            LastDonationDate = profile.LastDonationDate,
            CreatedAt = profile.CreatedAt
        };
    }
}