
using Hangfire;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Services;
using LifeLink.Application.Options;

namespace LifeLink.Api.BackgroundJobs;

public class BloodRequestExpirationJob
{
    private readonly IBloodRequestRepository _bloodRequestRepository;
    private readonly INotificationService _notificationService;
    private readonly BloodRequestExpirationOptions _options;
    private readonly ILogger<BloodRequestExpirationJob> _logger;

    public BloodRequestExpirationJob(
        IBloodRequestRepository bloodRequestRepository,
        INotificationService notificationService,
        Microsoft.Extensions.Options.IOptions<BloodRequestExpirationOptions> options,
        ILogger<BloodRequestExpirationJob> logger)
    {
        _bloodRequestRepository = bloodRequestRepository;
        _notificationService = notificationService;
        _options = options.Value;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3)]
    public async Task ExecuteAsync(
        CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;

        _logger.LogInformation(
            "Blood request expiration job started at {NowUtc}.",
            nowUtc);

        await SendExpirationRemindersAsync(
            nowUtc,
            cancellationToken);

        await ExpireOverdueRequestsAsync(
            nowUtc,
            cancellationToken);

        _logger.LogInformation(
            "Blood request expiration job completed.");
    }

    private async Task SendExpirationRemindersAsync(
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var reminderCutoffUtc = nowUtc.AddHours(
            _options.ReminderHoursBeforeExpiration);

        var requests =
            await _bloodRequestRepository.GetRequestsDueForReminderAsync(
                nowUtc,
                reminderCutoffUtc,
                cancellationToken);

        foreach (var request in requests)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Atomically claim the reminder before sending it.
            // This prevents concurrent Hangfire executions from
            // sending duplicate reminders.
            var claimed =
                await _bloodRequestRepository
                    .TryMarkExpirationReminderSentAsync(
                        request.Id,
                        nowUtc,
                        cancellationToken);

            if (!claimed)
                continue;

            try
            {
                await _notificationService.NotifyUserAsync(
                    request.RequesterId,
                    "BloodRequestExpiringSoon",
                    new
                    {
                        BloodRequestId = request.Id,
                        BloodGroup = request.BloodGroup,
                        HospitalName = request.HospitalName,
                        ExpiresAt = request.ExpiresAt,
                        Message =
                            $"Your {request.BloodGroup} blood request " +
                            $"will expire at {request.ExpiresAt:dd MMM yyyy HH:mm} UTC."
                    },
                    cancellationToken);

                _logger.LogInformation(
                    "Expiration reminder sent for request {RequestId}.",
                    request.Id);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to send expiration reminder for request {RequestId}.",
                    request.Id);
            }
        }
    }

    private async Task ExpireOverdueRequestsAsync(
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var expiredCandidates =
            await _bloodRequestRepository.GetExpiredRequestsAsync(
                nowUtc,
                cancellationToken);

        foreach (var request in expiredCandidates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Only the execution that successfully changes the
            // database status sends the expiration notification.
            var expired =
                await _bloodRequestRepository.TryExpireAsync(
                    request.Id,
                    nowUtc,
                    cancellationToken);

            if (!expired)
                continue;

            try
            {
                await _notificationService.NotifyUserAsync(
                    request.RequesterId,
                    "BloodRequestExpired",
                    new
                    {
                        BloodRequestId = request.Id,
                        BloodGroup = request.BloodGroup,
                        HospitalName = request.HospitalName,
                        ExpiresAt = request.ExpiresAt,
                        Message =
                            $"Your {request.BloodGroup} blood request " +
                            "has expired. You can reopen it if you still need donors."
                    },
                    cancellationToken);

                _logger.LogInformation(
                    "Request {RequestId} expired and requester was notified.",
                    request.Id);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Request {RequestId} expired, but its notification failed.",
                    request.Id);
            }
        }
    }
}
