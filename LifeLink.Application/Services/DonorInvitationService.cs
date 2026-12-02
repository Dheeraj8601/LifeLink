using LifeLink.Application.DTOs.DonorInvitations;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Services;
using LifeLink.Domain.Entities;
using LifeLink.Domain.Enums;

namespace LifeLink.Application.Services;

public class DonorInvitationService : IDonorInvitationService
{
    private readonly IDonorInvitationRepository _invitationRepository;
    private readonly IBloodRequestRepository _bloodRequestRepository;
    private readonly IDonorRepository _donorRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notificationService;
    private readonly IRequestResponseRepository _responseRepository;

    public DonorInvitationService(
    IDonorInvitationRepository invitationRepository,
    IBloodRequestRepository bloodRequestRepository,
    IDonorRepository donorRepository,
    IRequestResponseRepository responseRepository,
    IUnitOfWork unitOfWork,
    INotificationService notificationService)
    {
        _invitationRepository = invitationRepository;
        _bloodRequestRepository = bloodRequestRepository;
        _donorRepository = donorRepository;
        _responseRepository = responseRepository;
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
    }

    public async Task<int> CreateInvitationAsync(
        int bloodRequestId,
        int donorProfileId,
        int requesterUserId,
        double radiusKm = 20,
        CancellationToken cancellationToken = default)
    {
        if (bloodRequestId <= 0)
            throw new ArgumentException("Invalid blood request ID.");

        if (donorProfileId <= 0)
            throw new ArgumentException("Invalid donor profile ID.");

        if (requesterUserId <= 0)
            throw new ArgumentException("Invalid requester ID.");

        if (!double.IsFinite(radiusKm) ||
            radiusKm <= 0 ||
            radiusKm > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(radiusKm),
                "Radius must be greater than 0 and cannot exceed 100 km.");
        }

        int invitationId = 0;
        int donorUserId = 0;

        await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
        {
            var bloodRequest =
                await _bloodRequestRepository.GetByIdForUpdateAsync(
                    bloodRequestId,
                    transactionToken);

            if (bloodRequest is null)
                throw new KeyNotFoundException("Blood request not found.");

            if (bloodRequest.RequesterId != requesterUserId)
            {
                throw new UnauthorizedAccessException(
                    "You can invite donors only for your own blood requests.");
            }

            if (bloodRequest.IsExpired(DateTime.UtcNow) ||
                (bloodRequest.Status != BloodRequestStatus.Open &&
                bloodRequest.Status != BloodRequestStatus.PartiallyFulfilled))
            {
                throw new InvalidOperationException(
                    "This blood request has expired or is no longer accepting invitations.");
            }

            if (bloodRequest.Latitude is null ||
                bloodRequest.Longitude is null)
            {
                throw new InvalidOperationException(
                    "Hospital coordinates are not available for this request.");
            }

            var donor =
                await _donorRepository.GetEligibleDonorForInvitationAsync(
                    donorProfileId,
                    bloodRequest.BloodGroup,
                    (double)bloodRequest.Latitude.Value,
                    (double)bloodRequest.Longitude.Value,
                    radiusKm,
                    transactionToken);

            if (donor is null)
            {
                throw new InvalidOperationException(
                    "The selected donor is not eligible for this blood request. " +
                    "The donor must be verified, active, available, compatible, " +
                    "and within the permitted radius.");
            }

            var alreadyInvited =
                await _invitationRepository.ExistsAsync(
                    bloodRequestId,
                    donorProfileId,
                    transactionToken);

            if (alreadyInvited)
            {
                throw new InvalidOperationException(
                    "This donor has already been invited for this blood request.");
            }

            var invitation = new DonorInvitation(
                bloodRequestId,
                donorProfileId);

            await _invitationRepository.AddAsync(
                invitation,
                transactionToken);

            invitationId = invitation.Id;
            donorUserId = donor.UserId;

        }, cancellationToken);

        await _notificationService.NotifyUserAsync(
            donorUserId,
            "DonorInvitationReceived",
            new
            {
                InvitationId = invitationId,
                BloodRequestId = bloodRequestId,
                Message = "You have received a personal blood donation invitation.",
                CreatedAt = DateTime.UtcNow
            },
            cancellationToken);

        return invitationId;
    }

    public async Task<List<DonorInvitationResult>>
        GetInvitationsForRequesterAsync(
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

        if (bloodRequest is null)
            throw new KeyNotFoundException("Blood request not found.");

        if (bloodRequest.RequesterId != requesterUserId)
        {
            throw new UnauthorizedAccessException(
                "You can view invitations only for your own blood requests.");
        }

        return await _invitationRepository.GetByBloodRequestIdAsync(
            bloodRequestId,
            cancellationToken);
    }

    public async Task<List<DonorInvitationResult>>
        GetInvitationsForDonorAsync(
            int donorUserId,
            CancellationToken cancellationToken = default)
    {
        if (donorUserId <= 0)
            throw new ArgumentException("Invalid donor user ID.");

        return await _invitationRepository.GetByDonorUserIdAsync(
            donorUserId,
            cancellationToken);
    }

    public async Task RespondToInvitationAsync(
    int invitationId,
    int donorUserId,
    bool accept,
    CancellationToken cancellationToken = default)
    {
        if (invitationId <= 0 || donorUserId <= 0)
            throw new ArgumentException("Invalid invitation or donor ID.");

        int bloodRequestId = 0;
        int requesterUserId = 0;
        string status = string.Empty;

        await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
        {
            var donorInvitation =
                await _invitationRepository.GetByIdForDonorAsync(
                    invitationId,
                    donorUserId,
                    transactionToken);

            if (donorInvitation is null)
            {
                throw new KeyNotFoundException(
                    "Invitation not found for this donor.");
            }

            var invitation =
                await _invitationRepository.GetByIdForUpdateAsync(
                    invitationId,
                    transactionToken);

            if (invitation is null)
                throw new KeyNotFoundException("Invitation not found.");

            if (invitation.DonorProfileId != donorInvitation.DonorProfileId)
            {
                throw new UnauthorizedAccessException(
                    "You cannot respond to this invitation.");
            }

            var bloodRequest =
                await _bloodRequestRepository.GetByIdAsync(
                    invitation.BloodRequestId,
                    transactionToken);

            if (bloodRequest is null)
                throw new KeyNotFoundException("Blood request not found.");

            if (accept)
            {
                // 1. Ensure the blood request is still accepting donations.
                if (bloodRequest.IsExpired(DateTime.UtcNow) ||
                    (bloodRequest.Status != BloodRequestStatus.Open &&
                     bloodRequest.Status != BloodRequestStatus.PartiallyFulfilled))
                {
                    throw new InvalidOperationException(
                        "This blood request has expired and the invitation can no longer be accepted.");
                }

                // 2. Acquire the shared donor lock.
                // This serializes invitation acceptance with request-response acceptance.
                await _responseRepository.LockDonorForCommitmentAsync(
                    invitation.DonorProfileId,
                    transactionToken);

                // 3. Revalidate donor eligibility.
                var isEligible =
                    await _responseRepository.IsDonorEligibleForAcceptanceAsync(
                        invitation.DonorProfileId,
                        transactionToken);

                if (!isEligible)
                {
                    throw new InvalidOperationException(
                        "You are no longer eligible to accept this invitation. " +
                        "Your donor profile must be verified and available.");
                }

                // 4. Check all other active commitments.
                // No response ID is excluded because this is an invitation.
                var hasActiveCommitment =
                    await _responseRepository.HasOtherActiveCommitmentAsync(
                        invitation.DonorProfileId,
                        cancellationToken: transactionToken);

                if (hasActiveCommitment)
                {
                    throw new InvalidOperationException(
                        "You already have an active donation commitment. " +
                        "Complete or withdraw your existing commitment before accepting another invitation.");
                }

                // 5. Accept only after all validations succeed.
                invitation.Accept();
            }
            else
            {
                invitation.Decline();
            }

            await _invitationRepository.UpdateAsync(
                invitation,
                transactionToken);

            bloodRequestId = invitation.BloodRequestId;
            requesterUserId = bloodRequest.RequesterId;
            status = invitation.Status.ToString();

        }, cancellationToken);

        await _notificationService.NotifyUserAsync(
            requesterUserId,
            "DonorInvitationResponded",
            new
            {
                InvitationId = invitationId,
                BloodRequestId = bloodRequestId,
                Status = status,
                Message = $"The invited donor has {status.ToLowerInvariant()} your invitation.",
                CreatedAt = DateTime.UtcNow
            },
            cancellationToken);
    }

    public async Task CancelInvitationAsync(
        int invitationId,
        int requesterUserId,
        CancellationToken cancellationToken = default)
    {
        if (invitationId <= 0 || requesterUserId <= 0)
            throw new ArgumentException("Invalid invitation or requester ID.");

        int donorUserId = 0;
        int bloodRequestId = 0;

        await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
        {
            var invitation =
                await _invitationRepository.GetByIdForUpdateAsync(
                    invitationId,
                    transactionToken);

            if (invitation is null)
                throw new KeyNotFoundException("Invitation not found.");

            var bloodRequest =
                await _bloodRequestRepository.GetByIdAsync(
                    invitation.BloodRequestId,
                    transactionToken);

            if (bloodRequest is null)
                throw new KeyNotFoundException("Blood request not found.");

            if (bloodRequest.RequesterId != requesterUserId)
            {
                throw new UnauthorizedAccessException(
                    "You can cancel invitations only for your own blood requests.");
            }

            invitation.Cancel();

            await _invitationRepository.UpdateAsync(
                invitation,
                transactionToken);

            var donor = await _donorRepository.GetByIdAsync(
                invitation.DonorProfileId,
                transactionToken);

            if (donor is null)
                throw new KeyNotFoundException("Donor profile not found.");

            donorUserId = donor.UserId;
            bloodRequestId = invitation.BloodRequestId;

        }, cancellationToken);

        await _notificationService.NotifyUserAsync(
            donorUserId,
            "DonorInvitationCancelled",
            new
            {
                InvitationId = invitationId,
                BloodRequestId = bloodRequestId,
                Message = "A requester has cancelled a personal donation invitation.",
                CreatedAt = DateTime.UtcNow
            },
            cancellationToken);
    }
}