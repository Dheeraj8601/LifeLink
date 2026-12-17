using System.ComponentModel.DataAnnotations;
using LifeLink.Application.DTOs.Admin;
using LifeLink.Application.DTOs.Common;
using LifeLink.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeLink.Api.Controllers;

[ApiController]
[Route("api/admin/donors/reviewed")]
[Authorize(Roles = "Admin")]
public sealed class ReviewedDonorsController(IReviewedDonorQueryService reviewedDonors)
    : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<ReviewedDonorResponse>> Get(
        [FromQuery, RegularExpression("^(Accepted|Rejected)$")] string? status = null,
        [FromQuery, Range(1, int.MaxValue)] int pageNumber = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return reviewedDonors.GetReviewedDonorsAsync(status, pageNumber, pageSize, cancellationToken);
    }
}
