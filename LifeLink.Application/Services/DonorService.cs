
using LifeLink.Application.DTOs.Donors;
using LifeLink.Application.Exceptions;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Security;
using LifeLink.Application.Interfaces.Services;
using LifeLink.Application.Models.Donors;
using LifeLink.Application.Options;
using LifeLink.Domain.Entities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace LifeLink.Application.Services;

public class DonorService : IDonorService
{
    private readonly IDonorRepository _donorRepository;
    private readonly IDonorCooldownRepository _donorCooldownRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly DonorCooldownOptions _cooldownOptions;
    private readonly IMemoryCache? _memoryCache;
    private readonly DonorCacheVersion? _cacheVersion;

    private static readonly TimeSpan DonorCacheDuration =
        TimeSpan.FromSeconds(30);

    public DonorService(
        IDonorRepository donorRepository,
        IDonorCooldownRepository donorCooldownRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IOptions<DonorCooldownOptions> cooldownOptions,
        IMemoryCache? memoryCache = null,
        DonorCacheVersion? cacheVersion = null)
    {
        _donorRepository = donorRepository;
        _donorCooldownRepository = donorCooldownRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _cooldownOptions = cooldownOptions.Value;
        _memoryCache = memoryCache;
        _cacheVersion = cacheVersion;

        if (_cooldownOptions.CooldownDays <= 0)
        {
            throw new InvalidOperationException(
                "Donor cooldown days must be greater than zero.");
        }
    }

    public async Task<Donor?> GetDonorByIdAsync(
        int donorId,
        CancellationToken cancellationToken = default)
    {
        if (donorId <= 0)
        {
            throw new ArgumentException(
                "Donor ID must be greater than zero.",
                nameof(donorId));
        }

        var cacheKey = GetDonorCacheKey($"id:{donorId}");

        if (_memoryCache is not null &&
            _memoryCache.TryGetValue(cacheKey, out Donor? cachedDonor))
        {
            return cachedDonor;
        }

        var donor = await _donorRepository.GetByIdAsync(
            donorId,
            cancellationToken);

        if (donor is not null)
            CacheDonor(cacheKey, donor);

        return donor;
    }

    public async Task<Donor?> GetDonorByUserIdAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
        {
            throw new ArgumentException(
                "User ID must be greater than zero.",
                nameof(userId));
        }

        var cacheKey = GetDonorCacheKey($"user:{userId}");

        if (_memoryCache is not null &&
            _memoryCache.TryGetValue(cacheKey, out Donor? cachedDonor))
        {
            return cachedDonor;
        }

        var donor = await _donorRepository.GetByUserIdAsync(
            userId,
            cancellationToken);

        if (donor is not null)
            CacheDonor(cacheKey, donor);

        return donor;
    }

    public async Task<IReadOnlyList<Donor>> GetAvailableDonorsAsync(
        int cityId,
        string bloodGroup,
        CancellationToken cancellationToken = default)
    {
        if (cityId <= 0)
        {
            throw new ArgumentException(
                "City ID must be greater than zero.",
                nameof(cityId));
        }

        if (string.IsNullOrWhiteSpace(bloodGroup))
        {
            throw new ArgumentException(
                "Blood group is required.",
                nameof(bloodGroup));
        }

        var normalizedBloodGroup = bloodGroup.Trim().ToUpperInvariant();

        var cacheKey = GetDonorCacheKey(
            $"available:{cityId}:{normalizedBloodGroup}");

        if (_memoryCache is not null &&
            _memoryCache.TryGetValue(
                cacheKey,
                out IReadOnlyList<Donor>? cachedDonors) &&
            cachedDonors is not null)
        {
            return cachedDonors;
        }

        var donors = await _donorRepository.GetAvailableDonorsAsync(
            cityId,
            normalizedBloodGroup,
            cancellationToken);

        _memoryCache?.Set(
            cacheKey,
            donors,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = DonorCacheDuration
            });

        return donors;
    }

    public async Task<Donor> RegisterDonorAsync(
        RegisterDonorCommand command,
        CancellationToken cancellationToken = default)
    {
        var cityExists = await _donorRepository.CityExistsAsync(
            command.CityId,
            cancellationToken);

        if (!cityExists)
            throw new CityNotFoundException(command.CityId);

        var email = command.Email.Trim().ToLowerInvariant();

        var emailExists = await _donorRepository.EmailExistsAsync(
            email,
            cancellationToken);

        if (emailExists)
            throw new DuplicateEmailException(email);

        var passwordHash = _passwordHasher.HashPassword(
            command.Password);

        var user = new User
        {
            FullName = command.FullName.Trim(),
            Email = email,
            PasswordHash = passwordHash,
            PhoneNumber = command.PhoneNumber.Trim(),
            Role = "Donor",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var donor = new Donor
        {
            CityId = command.CityId,
            BloodGroup = command.BloodGroup,
            Latitude = command.Latitude,
            Longitude = command.Longitude,
            IsAvailable = true,
            IsVerified = false,
            LastDonationDate = null,
            CreatedAt = DateTime.UtcNow
        };

        await _donorRepository.RegisterAsync(
            user,
            donor,
            cancellationToken);

        InvalidateDonorCache();

        return donor;
    }

    public async Task<(
        IReadOnlyList<DonorMatchResult> Items,
        int TotalCount)> GetNearbyDonorsAsync(
        string bloodGroup,
        double hospitalLatitude,
        double hospitalLongitude,
        double radiusKm,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(bloodGroup))
        {
            throw new ArgumentException(
                "Blood group is required.",
                nameof(bloodGroup));
        }

        if (!double.IsFinite(hospitalLatitude) ||
            hospitalLatitude < -90 || hospitalLatitude > 90)
        {
            throw new ArgumentOutOfRangeException(
                nameof(hospitalLatitude),
                "Latitude must be between -90 and 90 degrees.");
        }

        if (!double.IsFinite(hospitalLongitude) ||
            hospitalLongitude < -180 || hospitalLongitude > 180)
        {
            throw new ArgumentOutOfRangeException(
                nameof(hospitalLongitude),
                "Longitude must be between -180 and 180 degrees.");
        }

        if (!double.IsFinite(radiusKm) ||
            radiusKm <= 0 || radiusKm > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(radiusKm),
                "Search radius must be greater than 0 and cannot exceed 100 km.");
        }

        if (pageNumber < 1)
            throw new ArgumentOutOfRangeException(nameof(pageNumber));

        if (pageSize < 1 || pageSize > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageSize),
                "Page size must be between 1 and 100.");
        }

        var skip = (long)(pageNumber - 1) * pageSize;

        if (skip > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageNumber),
                "Requested page number is too large.");
        }

        return await _donorRepository.GetNearbyDonorsAsync(
            bloodGroup.Trim().ToUpperInvariant(),
            hospitalLatitude,
            hospitalLongitude,
            radiusKm,
            pageNumber,
            pageSize,
            cancellationToken);
    }

    public async Task UpdateAvailabilityAsync(
        int userId,
        bool isAvailable,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
        {
            throw new ArgumentException(
                "User ID must be greater than zero.",
                nameof(userId));
        }

        await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
        {
            var donor =
                await _donorCooldownRepository.GetByUserIdForUpdateAsync(
                    userId,
                    transactionToken);

            if (donor is null)
            {
                throw new KeyNotFoundException(
                    "Donor profile was not found.");
            }

            if (isAvailable &&
                DonorCooldownPolicy.IsInCooldown(
                    donor.LastDonationDate,
                    _cooldownOptions))
            {
                var nextEligibleDate =
                    DonorCooldownPolicy.GetNextEligibleDate(
                        donor.LastDonationDate,
                        _cooldownOptions);

                throw new InvalidOperationException(
                    $"You cannot become available during your donation cooldown. " +
                    $"Your next eligible date is {nextEligibleDate:dd MMM yyyy}.");
            }

            await _donorCooldownRepository.UpdateAvailabilityAsync(
                donor.Id,
                isAvailable,
                transactionToken);

        }, cancellationToken);

        InvalidateDonorCache();
    }

    private string GetDonorCacheKey(string key)
    {
        var version = _cacheVersion?.Current ?? 0;
        return $"donors:v{version}:{key}";
    }

    private void CacheDonor(string key, Donor donor)
    {
        _memoryCache?.Set(
            key,
            donor,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = DonorCacheDuration
            });
    }

    private void InvalidateDonorCache()
    {
        _cacheVersion?.Invalidate();
    }
}
