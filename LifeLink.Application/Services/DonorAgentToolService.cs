
using LifeLink.Application.Interfaces.Services;
using LifeLink.Application.Options;
using LifeLink.Application.Services;
using LifeLink.Domain.Enums;
using Microsoft.Extensions.Options;

namespace LifeLink.Application.Services;

public class DonorAgentToolService : IDonorAgentToolService
{
    private readonly IDonorInvitationService _invitationService;
    private readonly IRequestResponseService _responseService;
    private readonly IDonorService _donorService;
    private readonly DonorCooldownOptions _cooldownOptions;

    public DonorAgentToolService(
        IDonorInvitationService invitationService,
        IRequestResponseService responseService,
        IDonorService donorService,
        IOptions<DonorCooldownOptions> cooldownOptions)
    {
        _invitationService = invitationService;
        _responseService = responseService;
        _donorService = donorService;
        _cooldownOptions = cooldownOptions.Value;
    }

    public async Task<object> ExecuteReadOnlyToolAsync(
        string toolName,
        int donorUserId,
        CancellationToken cancellationToken = default)
    {
        if (donorUserId <= 0)
        {
            throw new ArgumentException(
                "Invalid donor user ID.",
                nameof(donorUserId));
        }

        return toolName switch
        {
            "GetMyInvitations" =>
                await GetMyInvitationsAsync(
                    donorUserId,
                    cancellationToken),

            "GetMyPendingInvitations" =>
                await GetMyPendingInvitationsAsync(
                    donorUserId,
                    cancellationToken),

            "GetMyResponses" =>
                await GetMyResponsesAsync(
                    donorUserId,
                    cancellationToken),

            "GetMyAvailability" =>
                await GetMyAvailabilityAsync(
                    donorUserId,
                    cancellationToken),

            "GetMyActiveCommitments" =>
                await GetMyActiveCommitmentsAsync(
                    donorUserId,
                    cancellationToken),

            "GetWorkflowConsequences" =>
                GetWorkflowConsequences(),

            _ => throw new InvalidOperationException(
                $"The requested agent tool '{toolName}' is not supported.")
        };
    }

    private async Task<object> GetMyInvitationsAsync(
        int donorUserId,
        CancellationToken cancellationToken)
    {
        var invitations =
            await _invitationService.GetInvitationsForDonorAsync(
                donorUserId,
                cancellationToken);

        return new
        {
            TotalInvitations = invitations.Count,
            Invitations = invitations.Select(invitation => new
            {
                invitation.Id,
                invitation.BloodRequestId,
                invitation.HospitalName,
                invitation.HospitalAddress,
                invitation.RequestedBloodGroup,
                invitation.Status,
                invitation.CreatedAt,
                invitation.RespondedAt,
                invitation.CancelledAt
            }).ToList()
        };
    }

    private async Task<object> GetMyPendingInvitationsAsync(
        int donorUserId,
        CancellationToken cancellationToken)
    {
        var invitations =
            await _invitationService.GetInvitationsForDonorAsync(
                donorUserId,
                cancellationToken);

        var pendingInvitations = invitations
            .Where(invitation =>
                string.Equals(
                    invitation.Status,
                    nameof(DonorInvitationStatus.Pending),
                    StringComparison.OrdinalIgnoreCase))
            .ToList();

        return new
        {
            TotalPendingInvitations = pendingInvitations.Count,
            Invitations = pendingInvitations.Select(invitation => new
            {
                invitation.Id,
                invitation.BloodRequestId,
                invitation.HospitalName,
                invitation.HospitalAddress,
                invitation.RequestedBloodGroup,
                invitation.Status,
                invitation.CreatedAt
            }).ToList()
        };
    }

    private async Task<object> GetMyResponsesAsync(
        int donorUserId,
        CancellationToken cancellationToken)
    {
        var responses =
            await _responseService.GetResponsesForDonorAsync(
                donorUserId,
                cancellationToken);

        return new
        {
            TotalResponses = responses.Count,
            Responses = responses.Select(response => new
            {
                response.ResponseId,
                response.BloodRequestId,
                response.BloodGroup,
                response.HospitalName,
                response.HospitalAddress,
                response.UnitsRequired,
                Urgency = response.Urgency.ToString(),
                RequestStatus = response.RequestStatus.ToString(),
                ResponseStatus = response.ResponseStatus.ToString(),
                response.RespondedAt
            }).ToList()
        };
    }

    private async Task<object> GetMyAvailabilityAsync(
        int donorUserId,
        CancellationToken cancellationToken)
    {
        var donor = await _donorService.GetDonorByUserIdAsync(
            donorUserId,
            cancellationToken);

        if (donor is null)
        {
            return new
            {
                ProfileFound = false,
                Message = "Donor profile was not found."
            };
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var nextEligibleDate =
            DonorCooldownPolicy.GetNextEligibleDate(
                donor.LastDonationDate,
                _cooldownOptions);

        var isInCooldown =
            DonorCooldownPolicy.IsInCooldown(
                donor.LastDonationDate,
                _cooldownOptions,
                today);

        return new
        {
            ProfileFound = true,
            donor.BloodGroup,
            donor.IsAvailable,
            donor.IsVerified,
            donor.LastDonationDate,
            CooldownDays = _cooldownOptions.CooldownDays,
            NextEligibleDate = nextEligibleDate,
            IsInCooldown = isInCooldown
        };
    }

    private async Task<object> GetMyActiveCommitmentsAsync(
        int donorUserId,
        CancellationToken cancellationToken)
    {
        var invitations =
            await _invitationService.GetInvitationsForDonorAsync(
                donorUserId,
                cancellationToken);

        var responses =
            await _responseService.GetResponsesForDonorAsync(
                donorUserId,
                cancellationToken);

        var acceptedInvitations = invitations
            .Where(invitation =>
                string.Equals(
                    invitation.Status,
                    nameof(DonorInvitationStatus.Accepted),
                    StringComparison.OrdinalIgnoreCase))
            .Select(invitation => new
            {
                invitation.Id,
                invitation.BloodRequestId,
                invitation.HospitalName,
                invitation.HospitalAddress,
                BloodGroup = invitation.RequestedBloodGroup,
                invitation.CreatedAt,
                invitation.RespondedAt
            })
            .ToList();

        var acceptedResponses = responses
            .Where(response =>
                response.ResponseStatus == RequestResponseStatus.Accepted)
            .Select(response => new
            {
                response.ResponseId,
                response.BloodRequestId,
                response.HospitalName,
                response.HospitalAddress,
                BloodGroup = response.BloodGroup,
                response.UnitsRequired,
                response.RespondedAt
            })
            .ToList();

        return new
        {
            TotalAcceptedInvitations = acceptedInvitations.Count,
            TotalAcceptedResponses = acceptedResponses.Count,

            AcceptedInvitations = acceptedInvitations,
            AcceptedResponses = acceptedResponses,

            Note =
                "Accepted invitations and accepted request responses " +
                "are separate workflow records. Neither represents " +
                "a completed donation."
        };
    }

    private static object GetWorkflowConsequences()
    {
        return new
        {
            InvitationWorkflow = new
            {
                Pending =
                    "An invitation is awaiting the donor's response.",

                Accepted =
                    "The donor has accepted the invitation. " +
                    "This records willingness to coordinate the donation.",

                Declined =
                    "The donor has declined the invitation.",

                Cancelled =
                    "The requester has cancelled the invitation.",

                Rules = new[]
                {
                    "Only pending invitations can be accepted or declined.",
                    "An invitation cannot be responded to again after its status changes."
                }
            },

            RequestResponseWorkflow = new
            {
                Pending =
                    "The donor has submitted a response awaiting the requester's decision.",

                Accepted =
                    "The requester has accepted the donor's response. " +
                    "This is an active commitment, not a completed donation.",

                Rejected =
                    "The requester has rejected the donor's response.",

                Withdrawn =
                    "The donor has withdrawn a pending response.",

                Rules = new[]
                {
                    "Only pending responses can be withdrawn by the donor.",
                    "Accepted responses cannot be withdrawn through the current withdrawal workflow.",
                    "Donation fulfillment is recorded separately after confirmation."
                }
            },

            Important =
                "An accepted invitation and an accepted request response " +
                "are different records and must not be treated as interchangeable."
        };
    }
}
