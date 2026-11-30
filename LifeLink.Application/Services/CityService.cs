
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Services;
using LifeLink.Domain.Entities;
using Microsoft.Extensions.Caching.Memory;

namespace LifeLink.Application.Services;

public class CityService : ICityService
{
    private const string AllCitiesCacheKey = "cities:all";

    private static readonly TimeSpan CacheDuration =
        TimeSpan.FromMinutes(10);

    private readonly ICityRepository _cityRepository;
    private readonly IMemoryCache? _memoryCache;

    public CityService(
        ICityRepository cityRepository,
        IMemoryCache? memoryCache = null)
    {
        _cityRepository = cityRepository;
        _memoryCache = memoryCache;
    }

    public async Task<IReadOnlyList<City>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        if (_memoryCache is not null &&
            _memoryCache.TryGetValue(
                AllCitiesCacheKey,
                out IReadOnlyList<City>? cachedCities) &&
            cachedCities is not null)
        {
            return cachedCities;
        }

        var cities = await _cityRepository.GetAllAsync(
            cancellationToken);

        _memoryCache?.Set(
            AllCitiesCacheKey,
            cities,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = CacheDuration
            });

        return cities;
    }

    public async Task<City> CreateAsync(
        string name,
        string state,
        CancellationToken cancellationToken)
    {
        name = name.Trim();
        state = state.Trim();

        if (name.Length < 2 || name.Length > 100)
        {
            throw new ArgumentException(
                "City name must contain between 2 and 100 characters.");
        }

        if (state.Length < 2 || state.Length > 100)
        {
            throw new ArgumentException(
                "State name must contain between 2 and 100 characters.");
        }

        var exists = await _cityRepository.ExistsAsync(
            name,
            state,
            cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException(
                "This city already exists in the selected state.");
        }

        var city = await _cityRepository.AddAsync(
            new City
            {
                Name = name,
                State = state
            },
            cancellationToken);

        // The city list is now outdated.
        _memoryCache?.Remove(AllCitiesCacheKey);

        return city;
    }
}
