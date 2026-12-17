using LifeLink.Application.DTOs.Admin;
using LifeLink.Application.DTOs.Common;

namespace LifeLink.Application.Interfaces.Repositories;

public interface IReviewedDonorRepository
{
    Task<PagedResult<ReviewedDonorResponse>> GetReviewedDonorsAsync(
        string? status, int pageNumber, int pageSize, CancellationToken cancellationToken);
}
