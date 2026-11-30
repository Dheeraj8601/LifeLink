using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Services;
using LifeLink.Domain.Entities;

namespace LifeLink.Application.Services;

public class CityService : ICityService
{
    private readonly ICityRepository _cityRepository;

    public CityService(ICityRepository cityRepository)
    {
        _cityRepository = cityRepository;
    }

    public async Task<IReadOnlyList<City>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        return await _cityRepository.GetAllAsync(cancellationToken);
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

        return await _cityRepository.AddAsync(
            new City
            {
                Name = name,
                State = state
            },
            cancellationToken);
    }
}