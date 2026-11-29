using DomainInvitation = LifeLink.Domain.Entities.DonorInvitation;
using EfInvitation = LifeLink.Infrastructure.Data.Entities.DonorInvitation;
using LifeLink.Domain.Enums;

namespace LifeLink.Infrastructure.Mapping;

public static class DonorInvitationMapper
{
    public static EfInvitation ToEntity(DomainInvitation domain)
    {
        return new EfInvitation
        {
            Id = domain.Id,
            BloodRequestId = domain.BloodRequestId,
            DonorProfileId = domain.DonorProfileId,
            Status = domain.Status.ToString(),
            CreatedAt = domain.CreatedAt,
            RespondedAt = domain.RespondedAt,
            CancelledAt = domain.CancelledAt
        };
    }

    public static DomainInvitation ToDomain(EfInvitation entity)
    {
        if (!Enum.TryParse<DonorInvitationStatus>(
                entity.Status,
                ignoreCase: false,
                out var status) ||
            !Enum.IsDefined(status))
        {
            throw new InvalidOperationException(
                $"Invalid DonorInvitationStatus value '{entity.Status}' in database.");
        }

        return DomainInvitation.Reconstitute(
            entity.Id,
            entity.BloodRequestId,
            entity.DonorProfileId,
            status,
            entity.CreatedAt,
            entity.RespondedAt,
            entity.CancelledAt);
    }
}