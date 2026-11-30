using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Domain.Entities;
using LifeLink.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LifeLink.Infrastructure.Repositories;

public class CityRepository : ICityRepository
{
    private readonly LifeLinkDbContext _context;

    public CityRepository(LifeLinkDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<City>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        var cities = await _context.Cities
            .AsNoTracking()
            .OrderBy(city => city.Name)
            .ToListAsync(cancellationToken);

        return cities.Select(city => new City
        {
            Id = city.Id,
            Name = city.Name,
            State = city.State
        }).ToList();
    }

    public async Task<bool> ExistsAsync(
        string name,
        string state,
        CancellationToken cancellationToken)
    {
        return await _context.Cities.AnyAsync(
            city =>
                city.Name.ToLower() == name.ToLower() &&
                city.State.ToLower() == state.ToLower(),
            cancellationToken);
    }

    public async Task<City> AddAsync(
        City city,
        CancellationToken cancellationToken)
    {
        var entity = new LifeLink.Infrastructure.Data.Entities.City
        {
            Name = city.Name,
            State = city.State
        };

        await _context.Cities.AddAsync(entity, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return new City
        {
            Id = entity.Id,
            Name = entity.Name,
            State = entity.State
        };
    }
}