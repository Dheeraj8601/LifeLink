using LifeLink.Application.DTOs.Admin;
using LifeLink.Application.DTOs.Common;

namespace LifeLink.Application.Interfaces.Services;

public interface IReviewedDonorQueryService
{
    Task<PagedResult<ReviewedDonorResponse>> GetReviewedDonorsAsync(
        string? status, int pageNumber, int pageSize, CancellationToken cancellationToken);
}
