using LifeLink.Application.DTOs.Admin;
using LifeLink.Application.DTOs.Common;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Services;

namespace LifeLink.Application.Services;

public sealed class ReviewedDonorQueryService(IReviewedDonorRepository repository)
    : IReviewedDonorQueryService
{
    public Task<PagedResult<ReviewedDonorResponse>> GetReviewedDonorsAsync(
        string? status, int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        return repository.GetReviewedDonorsAsync(status, pageNumber, pageSize, cancellationToken);
    }
}
