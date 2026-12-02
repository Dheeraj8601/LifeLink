
using LifeLink.Application.DTOs.RequestResponses;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Domain.Entities;
using LifeLink.Domain.Enums;
using LifeLink.Infrastructure.Data;
using LifeLink.Infrastructure.Mapping;
using Microsoft.EntityFrameworkCore;

namespace LifeLink.Infrastructure.Repositories;

public class RequestResponseRepository : IRequestResponseRepository
{
    private readonly LifeLinkDbContext _context;

    public RequestResponseRepository(LifeLinkDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        RequestResponse response,
        CancellationToken cancellationToken = default)
    {
        var entity = RequestResponseMapper.ToEntity(response);

        await _context.RequestResponses.AddAsync(
            entity,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        response.Id = entity.Id;
    }

    public async Task<RequestResponse?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _context.RequestResponses
            .AsNoTracking()
            .FirstOrDefaultAsync(
                response => response.Id == id,
                cancellationToken);

        return entity is null
            ? null
            : RequestResponseMapper.ToDomain(entity);
    }

    public async Task<bool> ExistsAsync(
        int bloodRequestId,
        int donorId,
        CancellationToken cancellationToken = default)
    {
        return await _context.RequestResponses.AnyAsync(
            response =>
                response.BloodRequestId == bloodRequestId &&
                response.DonorId == donorId,
            cancellationToken);
    }

    public async Task<int?> GetEligibleDonorProfileIdAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DonorProfiles
            .Where(donor =>
                donor.UserId == userId &&
                donor.IsAvailable &&
                donor.IsVerified)
            .Select(donor => (int?)donor.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<string?> GetEligibleDonorBloodGroupAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DonorProfiles
            .Where(donor =>
                donor.UserId == userId &&
                donor.IsAvailable &&
                donor.IsVerified)
            .Select(donor => donor.BloodGroup)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<string?> GetDonorBloodGroupByProfileIdAsync(
        int donorProfileId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DonorProfiles
            .Where(donor => donor.Id == donorProfileId)
            .Select(donor => donor.BloodGroup)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<RequestResponse>> GetByBloodRequestIdAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default)
    {
        var entities = await _context.RequestResponses
            .AsNoTracking()
            .Where(response =>
                response.BloodRequestId == bloodRequestId)
            .OrderByDescending(response => response.RespondedAt)
            .ToListAsync(cancellationToken);

        return entities
            .Select(RequestResponseMapper.ToDomain)
            .ToList();
    }

    public async Task UpdateAsync(
        RequestResponse response,
        CancellationToken cancellationToken = default)
    {
        var entity = await _context.RequestResponses
            .FirstOrDefaultAsync(
                item => item.Id == response.Id,
                cancellationToken);

        if (entity is null)
        {
            throw new KeyNotFoundException(
                $"Response with ID {response.Id} was not found.");
        }

        entity.Status = response.Status.ToString();
        entity.RespondedAt = response.RespondedAt;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> GetAcceptedResponseCountAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default)
    {
        return await _context.RequestResponses
            .CountAsync(
                response =>
                    response.BloodRequestId == bloodRequestId &&
                    response.Status == "Accepted",
                cancellationToken);
    }

    public async Task<List<DonorResponseResult>> GetResponsesByDonorIdAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var results = await (
            from response in _context.RequestResponses
            join donor in _context.DonorProfiles
                on response.DonorId equals donor.Id
            join request in _context.BloodRequests
                on response.BloodRequestId equals request.Id
            where donor.UserId == userId
            orderby response.RespondedAt descending
            select new
            {
                ResponseId = response.Id,
                BloodRequestId = request.Id,
                BloodGroup = request.BloodGroup,
                HospitalName = request.HospitalName,
                HospitalAddress = request.HospitalAddress,
                UnitsRequired = request.UnitsRequired,
                Urgency = request.Urgency,
                RequestStatus = request.Status,
                ResponseStatus = response.Status,
                RespondedAt = response.RespondedAt
            })
            .ToListAsync(cancellationToken);

        return results.Select(item => new DonorResponseResult
        {
            ResponseId = item.ResponseId,
            BloodRequestId = item.BloodRequestId,
            BloodGroup = item.BloodGroup,
            HospitalName = item.HospitalName,
            HospitalAddress = item.HospitalAddress,
            UnitsRequired = item.UnitsRequired,
            Urgency = Enum.Parse<RequestUrgency>(item.Urgency),
            RequestStatus = Enum.Parse<BloodRequestStatus>(
                item.RequestStatus),
            ResponseStatus = Enum.Parse<RequestResponseStatus>(
                item.ResponseStatus),
            RespondedAt = item.RespondedAt
        }).ToList();
    }

    public async Task LockDonorForCommitmentAsync(
        int donorId,
        CancellationToken cancellationToken = default)
    {
        var donor = await _context.DonorProfiles
            .FromSqlInterpolated($"""
                SELECT *
                FROM dbo.DonorProfiles WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = {donorId}
                """)
            .AsTracking()
            .FirstOrDefaultAsync(cancellationToken);

        if (donor is null)
        {
            throw new KeyNotFoundException(
                "Donor profile was not found.");
        }

        if (!donor.IsAvailable)
        {
            throw new InvalidOperationException(
                "This donor is currently unavailable and cannot be accepted for a new blood request.");
        }
    }

    public async Task<bool> HasOtherActiveCommitmentAsync(
        int donorId,
        int? excludedResponseId = null,
        CancellationToken cancellationToken = default)
    {
        var currentTime = DateTime.UtcNow;

        // Check accepted responses linked to active blood requests.
        var hasAcceptedResponse = await _context.RequestResponses
            .AnyAsync(response =>
                response.DonorId == donorId &&
                (!excludedResponseId.HasValue ||
                 response.Id != excludedResponseId.Value) &&
                response.Status == "Accepted" &&
                _context.BloodRequests.Any(request =>
                    request.Id == response.BloodRequestId &&
                    (request.Status == "Open" ||
                     request.Status == "PartiallyFulfilled") &&
                    request.ExpiresAt > currentTime),
                cancellationToken);

        if (hasAcceptedResponse)
            return true;

        // Check accepted invitations linked to active blood requests.
        var hasAcceptedInvitation = await _context.DonorInvitations
            .AnyAsync(invitation =>
                invitation.DonorProfileId == donorId &&
                invitation.Status == "Accepted" &&
                _context.BloodRequests.Any(request =>
                    request.Id == invitation.BloodRequestId &&
                    (request.Status == "Open" ||
                     request.Status == "PartiallyFulfilled") &&
                    request.ExpiresAt > currentTime),
                cancellationToken);

        return hasAcceptedInvitation;
    }

    public async Task<bool> IsDonorEligibleForAcceptanceAsync(
        int donorProfileId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DonorProfiles
            .AnyAsync(
                donor =>
                    donor.Id == donorProfileId &&
                    donor.IsAvailable &&
                    donor.IsVerified,
                cancellationToken);
    }

    public async Task<int?> GetUserIdByDonorProfileIdAsync(
        int donorProfileId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DonorProfiles
            .AsNoTracking()
            .Where(donor => donor.Id == donorProfileId)
            .Select(donor => (int?)donor.UserId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<RequestResponse?> GetByIdForDonorAsync(
        int responseId,
        int donorUserId,
        CancellationToken cancellationToken = default)
    {
        var entity = await (
            from response in _context.RequestResponses.AsNoTracking()
            join donor in _context.DonorProfiles.AsNoTracking()
                on response.DonorId equals donor.Id
            where response.Id == responseId &&
                  donor.UserId == donorUserId
            select response
        ).FirstOrDefaultAsync(cancellationToken);

        return entity is null
            ? null
            : RequestResponseMapper.ToDomain(entity);
    }

    public async Task<int> WithdrawPendingResponsesByBloodRequestIdAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;

        return await _context.RequestResponses
            .Where(response =>
                response.BloodRequestId == bloodRequestId &&
                response.Status == "Pending")
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(response => response.Status, "Withdrawn")
                    .SetProperty(response => response.RespondedAt, nowUtc),
                cancellationToken);
    }

    public async Task<List<int>> GetPendingDonorUserIdsByBloodRequestIdAsync(
        int bloodRequestId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from response in _context.RequestResponses.AsNoTracking()
            join donor in _context.DonorProfiles.AsNoTracking()
                on response.DonorId equals donor.Id
            where response.BloodRequestId == bloodRequestId &&
                  response.Status == "Pending"
            select donor.UserId
        )
        .Distinct()
        .ToListAsync(cancellationToken);
    }
}
