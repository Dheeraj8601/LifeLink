
using DomainDonation = LifeLink.Domain.Entities.Donation;
using EfDonation = LifeLink.Infrastructure.Data.Entities.Donation;
using LifeLink.Domain.Enums;

namespace LifeLink.Infrastructure.Mapping;

public static class DonationMapper
{
    public static EfDonation ToEntity(DomainDonation domain)
    {
        return new EfDonation
        {
            Id = domain.Id,
            BloodRequestId = domain.BloodRequestId,
            DonorProfileId = domain.DonorProfileId,
            Status = domain.Status.ToString(),
            DonorConfirmedAt = domain.DonorConfirmedAt,
            RequesterConfirmedAt = domain.RequesterConfirmedAt,
            CreatedAt = domain.CreatedAt
        };
    }

    public static DomainDonation ToDomain(EfDonation entity)
    {
        if (!Enum.TryParse<DonationStatus>(
                entity.Status,
                ignoreCase: false,
                out var status) ||
            !Enum.IsDefined(status))
        {
            throw new InvalidOperationException(
                $"Invalid DonationStatus value '{entity.Status}' in database.");
        }

        return DomainDonation.Reconstitute(
            entity.Id,
            entity.BloodRequestId,
            entity.DonorProfileId,
            status,
            entity.DonorConfirmedAt,
            entity.RequesterConfirmedAt,
            entity.CreatedAt);
    }
}
