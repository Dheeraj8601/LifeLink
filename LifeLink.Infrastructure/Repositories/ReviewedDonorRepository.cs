using LifeLink.Application.DTOs.Admin;
using LifeLink.Application.DTOs.Common;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LifeLink.Infrastructure.Repositories;

public sealed class ReviewedDonorRepository(LifeLinkDbContext context) : IReviewedDonorRepository
{
    public async Task<PagedResult<ReviewedDonorResponse>> GetReviewedDonorsAsync(
        string? status, int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        // VerificationStatus is maintained by the existing admin procedures
        // and is not mapped on the scaffolded DonorProfile entity.
        var donors = context.Database.SqlQuery<ReviewedDonorRow>(
            $"""
            SELECT DP.Id AS DonorId, U.FullName AS Name, DP.BloodGroup, C.Name AS Place,
                DP.VerificationStatus
            FROM dbo.DonorProfiles DP
            INNER JOIN dbo.Users U ON U.Id = DP.UserId
            INNER JOIN dbo.Cities C ON C.Id = DP.CityId
            WHERE DP.VerificationStatus IN ('Verified', 'Rejected')
            """);

        if (status is not null)
        {
            var verificationStatus = status == "Accepted" ? "Verified" : status;
            donors = donors.Where(donor => donor.VerificationStatus == verificationStatus);
        }

        var totalCount = await donors.CountAsync(cancellationToken);
        var offset = (pageNumber - 1L) * pageSize;
        var result = new PagedResult<ReviewedDonorResponse>
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        if (offset < totalCount)
        {
            result.Items = await donors
                .OrderBy(donor => donor.DonorId)
                .Skip((int)offset)
                .Take(pageSize)
                .Select(donor => new ReviewedDonorResponse(
                    donor.Name,
                    donor.BloodGroup,
                    donor.Place,
                    donor.VerificationStatus == "Verified" ? "Accepted" : "Rejected"))
                .ToListAsync(cancellationToken);
        }

        return result;
    }

    private sealed class ReviewedDonorRow
    {
        public int DonorId { get; set; }
        public string Name { get; set; } = null!;
        public string BloodGroup { get; set; } = null!;
        public string Place { get; set; } = null!;
        public string VerificationStatus { get; set; } = null!;
    }
}
