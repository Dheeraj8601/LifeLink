using LifeLink.Application.DTOs.Donations;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Services;
using LifeLink.Domain.Entities;
using LifeLink.Domain.Enums;

namespace LifeLink.Application.Services;

public class DonationService : IDonationService
{
    private readonly IDonationRepository _donationRepository;
    private readonly IBloodRequestRepository _bloodRequestRepository;
    private readonly IDonorCooldownRepository _donorCooldownRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notificationService;

    public DonationService(
        IDonationRepository donationRepository,
        IBloodRequestRepository bloodRequestRepository,
        IDonorCooldownRepository donorCooldownRepository,
        IUnitOfWork unitOfWork,
        INotificationService notificationService)
    {
        _donationRepository = donationRepository;
        _bloodRequestRepository = bloodRequestRepository;
        _donorCooldownRepository = donorCooldownRepository;
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
    }

    public async Task<int> ConfirmDonationByDonorAsync(
        int bloodRequestId,
        int donorUserId,
        CancellationToken cancellationToken = default)
    {
        if (bloodRequestId <= 0 || donorUserId <= 0)
            throw new ArgumentException("Invalid blood request or donor ID.");

        int donationId = 0;
        int requesterUserId = 0;
        int donorProfileId = 0;

        await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
        {
            var bloodRequest =
                await _bloodRequestRepository.GetByIdForUpdateAsync(
                    bloodRequestId,
                    transactionToken);

            if (bloodRequest is null)
                throw new KeyNotFoundException("Blood request not found.");

            if (bloodRequest.IsExpired(DateTime.UtcNow) ||
                (bloodRequest.Status != BloodRequestStatus.Open &&
                bloodRequest.Status != BloodRequestStatus.PartiallyFulfilled))
            {
                throw new InvalidOperationException(
                    "This blood request has expired or is no longer accepting donations.");
            }

            var profileId =
                await _donationRepository.GetDonorProfileIdByUserIdAsync(
                    donorUserId,
                    transactionToken);

            if (!profileId.HasValue)
            {
                throw new InvalidOperationException(
                    "A registered donor profile is required.");
            }

            donorProfileId = profileId.Value;

            var hasAcceptedParticipation =
                await _donationRepository.HasAcceptedParticipationAsync(
                    bloodRequestId,
                    donorProfileId,
                    transactionToken);

            if (!hasAcceptedParticipation)
            {
                throw new InvalidOperationException(
                    "You must have an accepted response or accepted invitation " +
                    "before confirming a donation.");
            }

            var alreadyExists =
                await _donationRepository.ExistsAsync(
                    bloodRequestId,
                    donorProfileId,
                    transactionToken);

            if (alreadyExists)
            {
                throw new InvalidOperationException(
                    "You have already submitted a donation confirmation for this request.");
            }

            var activeDonationCount =
                await _donationRepository.GetActiveDonationCountAsync(
                    bloodRequestId,
                    transactionToken);

            if (activeDonationCount >= bloodRequest.UnitsRequired)
            {
                throw new InvalidOperationException(
                    "The required number of donation confirmations has already been reached.");
            }

            var donation = new Donation(
                bloodRequestId,
                donorProfileId);

            await _donationRepository.AddAsync(
                donation,
                transactionToken);

            donationId = donation.Id;
            requesterUserId = bloodRequest.RequesterId;

        }, cancellationToken);

        await _notificationService.NotifyUserAsync(
            requesterUserId,
            "DonationAwaitingRequesterConfirmation",
            new
            {
                DonationId = donationId,
                BloodRequestId = bloodRequestId,
                DonorProfileId = donorProfileId,
                Message = "A donor has confirmed that the donation took place. Please verify it.",
                CreatedAt = DateTime.UtcNow
            },
            cancellationToken);

        return donationId;
    }

    public async Task<DonationConfirmationResult> ConfirmDonationByRequesterAsync(
        int donationId,
        int requesterUserId,
        CancellationToken cancellationToken = default)
    {
        return await UpdateDonationConfirmationAsync(
            donationId,
            requesterUserId,
            confirm: true,
            cancellationToken);
    }

    public async Task<DonationConfirmationResult> DisputeDonationAsync(
        int donationId,
        int requesterUserId,
        CancellationToken cancellationToken = default)
    {
        return await UpdateDonationConfirmationAsync(
            donationId,
            requesterUserId,
            confirm: false,
            cancellationToken);
    }

    private async Task<DonationConfirmationResult> UpdateDonationConfirmationAsync(
        int donationId,
        int requesterUserId,
        bool confirm,
        CancellationToken cancellationToken)
    {
        if (donationId <= 0 || requesterUserId <= 0)
            throw new ArgumentException("Invalid donation or requester ID.");

        int donorUserId = 0;
        DonationConfirmationResult? result = null;

        await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
        {
            var initialDonation =
                await _donationRepository.GetByIdAsync(
                    donationId,
                    transactionToken);

            if (initialDonation is null)
                throw new KeyNotFoundException("Donation not found.");

            var bloodRequest =
                await _bloodRequestRepository.GetByIdForUpdateAsync(
                    initialDonation.BloodRequestId,
                    transactionToken);

            if (bloodRequest is null)
                throw new KeyNotFoundException("Blood request not found.");

            if (bloodRequest.RequesterId != requesterUserId)
            {
                throw new UnauthorizedAccessException(
                    "You are not authorized to confirm this donation.");
            }

            if (bloodRequest.Status == BloodRequestStatus.Cancelled)
            {
                throw new InvalidOperationException(
                    "Donations cannot be confirmed or disputed because this blood request has been cancelled.");
            }

            var donation =
                await _donationRepository.GetByIdForUpdateAsync(
                    donationId,
                    transactionToken);

            if (donation is null ||
                donation.BloodRequestId != bloodRequest.Id)
            {
                throw new KeyNotFoundException("Donation not found.");
            }

            if (confirm)
            {
                donation.ConfirmByRequester();
            }
            else
            {
                donation.DisputeByRequester();
            }

            await _donationRepository.UpdateAsync(
                donation,
                transactionToken);

            // Only requester-confirmed donations count toward fulfillment.
            var confirmedUnits =
                await _donationRepository.GetConfirmedDonationCountAsync(
                    bloodRequest.Id,
                    transactionToken);

            if (confirmedUnits >= bloodRequest.UnitsRequired)
            {
                if (bloodRequest.Status != BloodRequestStatus.Fulfilled)
                {
                    bloodRequest.UpdateStatus(
                        BloodRequestStatus.Fulfilled);

                    await _bloodRequestRepository.UpdateAsync(
                        bloodRequest,
                        transactionToken);
                }
            }
            else if (confirmedUnits > 0 &&
                     bloodRequest.Status == BloodRequestStatus.Open)
            {
                bloodRequest.UpdateStatus(
                    BloodRequestStatus.PartiallyFulfilled);

                await _bloodRequestRepository.UpdateAsync(
                    bloodRequest,
                    transactionToken);
            }

            // Automatic donor cooldown is triggered only when the requester
            // confirms the donation. A disputed donation does not trigger it.
            if (confirm)
            {
                await _donorCooldownRepository.MarkDonationCompletedAsync(
                    donation.DonorProfileId,
                    DateOnly.FromDateTime(DateTime.UtcNow),
                    transactionToken);
            }

            var donorId =
                await _donationRepository.GetDonorUserIdByProfileIdAsync(
                    donation.DonorProfileId,
                    transactionToken);

            if (!donorId.HasValue)
                throw new KeyNotFoundException("Donor user not found.");

            donorUserId = donorId.Value;

            result = new DonationConfirmationResult
            {
                DonationId = donation.Id,
                BloodRequestId = bloodRequest.Id,
                DonationStatus = donation.Status.ToString(),
                ConfirmedUnits = confirmedUnits,
                UnitsRequired = bloodRequest.UnitsRequired,
                BloodRequestStatus = bloodRequest.Status.ToString(),
                Message = confirm
                    ? "Donation confirmed successfully. The donor is now unavailable during the cooldown period."
                    : "Donation was marked as disputed."
            };

        }, cancellationToken);

        var eventName = confirm
            ? "DonationConfirmed"
            : "DonationDisputed";

        await _notificationService.NotifyUserAsync(
            donorUserId,
            eventName,
            new
            {
                DonationId = donationId,
                BloodRequestId = result!.BloodRequestId,
                DonationStatus = result.DonationStatus,
                ConfirmedUnits = result.ConfirmedUnits,
                UnitsRequired = result.UnitsRequired,
                BloodRequestStatus = result.BloodRequestStatus,
                Message = confirm
                    ? "The requester has confirmed your donation. You are now unavailable during your donation cooldown."
                    : "The requester has disputed your donation confirmation.",
                CreatedAt = DateTime.UtcNow
            },
            cancellationToken);

        return result!;
    }

    public async Task<List<DonationResult>> GetDonationsForDonorAsync(
        int donorUserId,
        CancellationToken cancellationToken = default)
    {
        if (donorUserId <= 0)
            throw new ArgumentException("Invalid donor user ID.");

        return await _donationRepository.GetByDonorUserIdAsync(
            donorUserId,
            cancellationToken);
    }

    public async Task<List<DonationResult>> GetDonationsForRequesterAsync(
        int bloodRequestId,
        int requesterUserId,
        CancellationToken cancellationToken = default)
    {
        if (bloodRequestId <= 0 || requesterUserId <= 0)
            throw new ArgumentException("Invalid request or requester ID.");

        var bloodRequest =
            await _bloodRequestRepository.GetByIdAsync(
                bloodRequestId,
                cancellationToken);

        if (bloodRequest is null ||
            bloodRequest.RequesterId != requesterUserId)
        {
            throw new KeyNotFoundException("Blood request not found.");
        }

        return await _donationRepository.GetByBloodRequestIdAsync(
            bloodRequestId,
            cancellationToken);
    }
}