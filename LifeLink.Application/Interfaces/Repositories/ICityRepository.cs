using LifeLink.Domain.Entities;

namespace LifeLink.Application.Interfaces.Repositories;

public interface ICityRepository
{
    Task<IReadOnlyList<City>> GetAllAsync(
        CancellationToken cancellationToken);

    Task<bool> ExistsAsync(
        string name,
        string state,
        CancellationToken cancellationToken);

    Task<City> AddAsync(
        City city,
        CancellationToken cancellationToken);
}