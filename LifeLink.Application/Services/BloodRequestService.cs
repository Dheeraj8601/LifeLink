
using LifeLink.Application.DTOs.BloodRequests;
using LifeLink.Application.DTOs.Common;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Services;
using LifeLink.Application.Options;
using LifeLink.Domain.Entities;
using LifeLink.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LifeLink.Application.Services;

public class BloodRequestService : IBloodRequestService
{
    private readonly IBloodRequestRepository _repository;
    private readonly IDonationRepository _donationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBloodRequestNotificationScheduler _notificationScheduler;
    private readonly BloodRequestExpirationOptions _expirationOptions;
    private readonly ILogger<BloodRequestService> _logger;
    private readonly IRequestResponseRepository _requestResponseRepository;
    private readonly IDonorInvitationRepository _donorInvitationRepository;
    private readonly INotificationService _notificationService;
    private static readonly HashSet<string> ValidBloodGroups =
    [
        "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"
    ];

    public BloodRequestService(
        IBloodRequestRepository repository,
        IDonationRepository donationRepository,
        IUnitOfWork unitOfWork,
        IBloodRequestNotificationScheduler notificationScheduler,
        IOptions<BloodRequestExpirationOptions> expirationOptions,
        IRequestResponseRepository requestResponseRepository,
        IDonorInvitationRepository donorInvitationRepository,
        INotificationService notificationService,
        ILogger<BloodRequestService> logger)
    {
        _repository = repository;
        _donationRepository = donationRepository;
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
        _notificationScheduler = notificationScheduler;
        _expirationOptions = expirationOptions.Value;
        _requestResponseRepository = requestResponseRepository;
        _donorInvitationRepository = donorInvitationRepository;
        _logger = logger;
    }

    public async Task<BloodRequestResult> CreateBloodRequestAsync(
        CreateBloodRequestCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.RequesterId <= 0 ||
            !await _repository.IsActiveRequesterAsync(
                command.RequesterId,
                cancellationToken))
        {
            throw new ArgumentException(
                "Invalid requester. An active requester account is required.");
        }

        if (!await _repository.CityExistsAsync(
                command.CityId,
                cancellationToken))
        {
            throw new ArgumentException(
                $"City with ID {command.CityId} does not exist.");
        }

        if (string.IsNullOrWhiteSpace(command.BloodGroup) ||
            !ValidBloodGroups.Contains(
                command.BloodGroup.Trim().ToUpperInvariant()))
        {
            throw new ArgumentException("Invalid blood group.");
        }

        if (string.IsNullOrWhiteSpace(command.HospitalName))
            throw new ArgumentException("Hospital name is required.");

        if (string.IsNullOrWhiteSpace(command.HospitalAddress))
            throw new ArgumentException("Hospital address is required.");

        if (command.Latitude.HasValue != command.Longitude.HasValue)
        {
            throw new ArgumentException(
                "Both latitude and longitude must be provided together.");
        }

        if (command.Latitude.HasValue &&
            (command.Latitude < -90 || command.Latitude > 90))
        {
            throw new ArgumentException(
                "Latitude must be between -90 and 90 degrees.");
        }

        if (command.Longitude.HasValue &&
            (command.Longitude < -180 || command.Longitude > 180))
        {
            throw new ArgumentException(
                "Longitude must be between -180 and 180 degrees.");
        }

        if (command.UnitsRequired <= 0)
        {
            throw new ArgumentException(
                "Units required must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(command.Urgency) ||
            !Enum.TryParse<RequestUrgency>(
                command.Urgency.Trim(),
                true,
                out var urgency) ||
            !Enum.IsDefined(urgency))
        {
            throw new ArgumentException("Invalid request urgency.");
        }

        var nowUtc = DateTime.UtcNow;

        var bloodRequest = new BloodRequest
        {
            RequesterId = command.RequesterId,
            CityId = command.CityId,
            BloodGroup = command.BloodGroup.Trim().ToUpperInvariant(),
            HospitalName = command.HospitalName.Trim(),
            HospitalAddress = command.HospitalAddress.Trim(),
            Latitude = command.Latitude,
            Longitude = command.Longitude,
            UnitsRequired = command.UnitsRequired,
            Urgency = urgency,
            Status = BloodRequestStatus.Open,
            Description = command.Description?.Trim(),
            CreatedAt = nowUtc,
            ExpiresAt = nowUtc.AddHours(
                _expirationOptions.ExpirationHours),
            ReopenCount = 0
        };

        await _repository.AddAsync(
            bloodRequest,
            cancellationToken);

        // Schedule nearby donor matching after saving the request.
        if (bloodRequest.Latitude.HasValue &&
            bloodRequest.Longitude.HasValue)
        {
            try
            {
                var jobId =
                    _notificationScheduler.EnqueueDonorNotification(
                        bloodRequest.Id);

                _logger.LogInformation(
                    "Donor notification job {JobId} enqueued for request {RequestId}.",
                    jobId,
                    bloodRequest.Id);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to enqueue donor notifications for request {RequestId}.",
                    bloodRequest.Id);
            }
        }

        return await MapToResultAsync(bloodRequest, cancellationToken);
    }

    public async Task<BloodRequestResult?> GetBloodRequestByIdAsync(
        int id,
        int currentUserId,
        string currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var bloodRequest = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (bloodRequest is null)
            return null;

        // A delayed Hangfire execution must not make an overdue
        // request visible to donors.
        if (bloodRequest.IsExpired(DateTime.UtcNow))
        {
            if (currentUserRole == "Donor")
                return null;

            bloodRequest.UpdateStatus(BloodRequestStatus.Expired);
            await _repository.UpdateAsync(
                bloodRequest,
                cancellationToken);
        }

        bool hasAccess = currentUserRole switch
        {
            "Requester" => bloodRequest.RequesterId == currentUserId,

            "Donor" =>
                bloodRequest.Status is BloodRequestStatus.Open
                    or BloodRequestStatus.PartiallyFulfilled,

            "Admin" => true,

            _ => false
        };

        return hasAccess
            ? await MapToResultAsync(bloodRequest, cancellationToken)
            : null;
    }

    public async Task<List<BloodRequestResult>> GetMyBloodRequestsAsync(
        int requesterId,
        CancellationToken cancellationToken = default)
    {
        if (requesterId <= 0)
            throw new ArgumentException("Invalid requester ID.");

        var requests = await _repository.GetByRequesterIdAsync(
            requesterId,
            cancellationToken);

        var results = new List<BloodRequestResult>();

        foreach (var request in requests)
        {
            if (request.IsExpired(DateTime.UtcNow))
                request.Status = BloodRequestStatus.Expired;

            results.Add(
                await MapToResultAsync(request, cancellationToken));
        }

        return results;
    }



    public async Task<PagedResult<BloodRequestResult>> GetOpenRequestsAsync(
        PaginationRequest pagination,
        CancellationToken cancellationToken = default)
    {
        if (pagination.PageNumber < 1)
        {
            throw new ArgumentException(
                "Page number must be greater than zero.");
        }

        if (pagination.PageSize < 1 || pagination.PageSize > 50)
        {
            throw new ArgumentException(
                "Page size must be between 1 and 50.");
        }

        var (requests, totalCount) =
            await _repository.GetOpenRequestsAsync(
                pagination.PageNumber,
                pagination.PageSize,
                cancellationToken);

        var mappedResults = new List<BloodRequestResult>();

        foreach (var request in requests)
        {
            var mappedResult = await MapToResultAsync(
                request,
                cancellationToken);

            mappedResults.Add(mappedResult);
        }

        return new PagedResult<BloodRequestResult>
        {
            Items = mappedResults,
            PageNumber = pagination.PageNumber,
            PageSize = pagination.PageSize,
            TotalCount = totalCount
        };
    }





    public async Task<BloodRequestResult> CancelBloodRequestAsync(
        int bloodRequestId,
        int requesterId,
        CancellationToken cancellationToken = default)
    {
        if (bloodRequestId <= 0 || requesterId <= 0)
        {
            throw new ArgumentException(
                "Invalid request or requester ID.");
        }

        BloodRequest? cancelledRequest = null;
        List<int> affectedDonorUserIds = [];

        await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
        {
            var request = await _repository.GetByIdForUpdateAsync(
                bloodRequestId,
                transactionToken);

            if (request is null)
            {
                throw new KeyNotFoundException(
                    "Blood request not found.");
            }

            if (request.RequesterId != requesterId)
            {
                throw new UnauthorizedAccessException(
                    "You are not authorized to cancel this blood request.");
            }

            var nowUtc = DateTime.UtcNow;

            // An expired request must become Expired, not Cancelled.
            if (request.IsExpired(nowUtc))
            {
                request.Expire(nowUtc);

                await _repository.UpdateAsync(
                    request,
                    transactionToken);

                return;
            }

            if (request.Status != BloodRequestStatus.Open &&
                request.Status != BloodRequestStatus.PartiallyFulfilled)
            {
                throw new InvalidOperationException(
                    $"A request with status {request.Status} cannot be cancelled.");
            }

            // Collect all affected donors BEFORE modifying their records.
            var responseDonorIds =
                await _requestResponseRepository
                    .GetPendingDonorUserIdsByBloodRequestIdAsync(
                        bloodRequestId,
                        transactionToken);

            var invitationDonorIds =
                await _donorInvitationRepository
                    .GetPendingDonorUserIdsByBloodRequestIdAsync(
                        bloodRequestId,
                        transactionToken);

            var donationDonorIds =
                await _donationRepository
                    .GetPendingDonationDonorUserIdsByBloodRequestIdAsync(
                        bloodRequestId,
                        transactionToken);

            affectedDonorUserIds = responseDonorIds
                .Concat(invitationDonorIds)
                .Concat(donationDonorIds)
                .Distinct()
                .ToList();

            // Cancel the blood request.
            request.UpdateStatus(BloodRequestStatus.Cancelled);

            await _repository.UpdateAsync(
                request,
                transactionToken);

            // Withdraw pending donor responses.
            var withdrawnResponses =
                await _requestResponseRepository
                    .WithdrawPendingResponsesByBloodRequestIdAsync(
                        bloodRequestId,
                        transactionToken);

            // Cancel pending donor invitations.
            var cancelledInvitations =
                await _donorInvitationRepository
                    .CancelPendingInvitationsByBloodRequestIdAsync(
                        bloodRequestId,
                        transactionToken);

            // Cancel pending donation confirmations.
            var cancelledDonations =
                await _donationRepository
                    .CancelPendingDonationsByBloodRequestIdAsync(
                        bloodRequestId,
                        transactionToken);

            _logger.LogInformation(
                "Blood request {BloodRequestId} cancelled. " +
                "Withdrawn responses: {WithdrawnResponses}. " +
                "Cancelled invitations: {CancelledInvitations}. " +
                "Cancelled donations: {CancelledDonations}.",
                bloodRequestId,
                withdrawnResponses,
                cancelledInvitations,
                cancelledDonations);

            cancelledRequest = request;

        }, cancellationToken);

        // Expiration was committed independently.
        if (cancelledRequest is null)
        {
            throw new InvalidOperationException(
                "This blood request has expired and cannot be cancelled.");
        }

        // Notify affected donors AFTER the transaction commits.
        foreach (var donorUserId in affectedDonorUserIds)
        {
            try
            {
                await _notificationService.NotifyUserAsync(
                    donorUserId,
                    "BloodRequestCancelled",
                    new
                    {
                        BloodRequestId = bloodRequestId,
                        Message =
                            "The requester has cancelled this blood request. " +
                            "Any pending response, invitation, or donation confirmation " +
                            "associated with it is no longer active.",
                        CreatedAt = DateTime.UtcNow
                    },
                    cancellationToken);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to notify donor {DonorUserId} about cancellation of blood request {BloodRequestId}.",
                    donorUserId,
                    bloodRequestId);
            }
        }

        return await MapToResultAsync(
            cancelledRequest,
            cancellationToken);
    }


    public async Task<BloodRequestResult> ReopenBloodRequestAsync(
        int bloodRequestId,
        int requesterId,
        CancellationToken cancellationToken = default)
    {
        if (bloodRequestId <= 0 || requesterId <= 0)
            throw new ArgumentException("Invalid request or requester ID.");

        BloodRequest? reopenedRequest = null;

        await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
        {
            var request = await _repository.GetByIdForUpdateAsync(
                bloodRequestId,
                transactionToken);

            if (request is null)
                throw new KeyNotFoundException("Blood request not found.");

            if (request.RequesterId != requesterId)
            {
                throw new UnauthorizedAccessException(
                    "You are not authorized to reopen this request.");
            }

            // If the deadline passed but Hangfire has not processed
            // the request yet, transition it to Expired first.
            if (request.IsExpired(DateTime.UtcNow))
            {
                request.Expire(DateTime.UtcNow);

                await _repository.UpdateAsync(
                    request,
                    transactionToken);
            }

            if (request.Status != BloodRequestStatus.Expired)
            {
                throw new InvalidOperationException(
                    "Only expired blood requests can be reopened.");
            }

            var confirmedUnits =
                await _donationRepository.GetConfirmedDonationCountAsync(
                    bloodRequestId,
                    transactionToken);

            request.Reopen(
                DateTime.UtcNow,
                TimeSpan.FromHours(_expirationOptions.ExpirationHours),
                confirmedUnits > 0);

            await _repository.UpdateAsync(
                request,
                transactionToken);

            reopenedRequest = request;
        }, cancellationToken);

        if (reopenedRequest is null)
            throw new InvalidOperationException("Request reopening failed.");

        // Re-notify nearby donors when coordinates are available.
        if (reopenedRequest.Latitude.HasValue &&
            reopenedRequest.Longitude.HasValue)
        {
            try
            {
                _notificationScheduler.EnqueueDonorNotification(
                    reopenedRequest.Id);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to enqueue donor notifications after reopening request {RequestId}.",
                    reopenedRequest.Id);
            }
        }

        return await MapToResultAsync(reopenedRequest, cancellationToken);
    }

    private async Task<BloodRequestResult> MapToResultAsync(
    BloodRequest bloodRequest,
    CancellationToken cancellationToken = default)
    {
        var confirmedUnits =
            await _donationRepository.GetConfirmedDonationCountAsync(
                bloodRequest.Id,
                cancellationToken);

        return new BloodRequestResult
        {
            Id = bloodRequest.Id,
            RequesterId = bloodRequest.RequesterId,
            CityId = bloodRequest.CityId,
            BloodGroup = bloodRequest.BloodGroup,
            HospitalName = bloodRequest.HospitalName,
            HospitalAddress = bloodRequest.HospitalAddress,
            Latitude = bloodRequest.Latitude,
            Longitude = bloodRequest.Longitude,
            UnitsRequired = bloodRequest.UnitsRequired,
            ConfirmedUnits = confirmedUnits,
            Urgency = bloodRequest.Urgency.ToString(),
            Status = bloodRequest.Status.ToString(),
            CreatedAt = bloodRequest.CreatedAt,
            ExpiresAt = bloodRequest.ExpiresAt,
            ReopenedAt = bloodRequest.ReopenedAt,
            ReopenCount = bloodRequest.ReopenCount,
            Description = bloodRequest.Description
        };
    }
}
