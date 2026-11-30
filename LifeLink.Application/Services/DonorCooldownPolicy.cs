using LifeLink.Application.Options;

namespace LifeLink.Application.Services;

public static class DonorCooldownPolicy
{
    public static DateOnly? GetNextEligibleDate(
        DateOnly? lastDonationDate,
        DonorCooldownOptions options)
    {
        if (!lastDonationDate.HasValue)
            return null;

        return lastDonationDate.Value.AddDays(options.CooldownDays);
    }

    public static bool IsInCooldown(
        DateOnly? lastDonationDate,
        DonorCooldownOptions options,
        DateOnly? today = null)
    {
        var nextEligibleDate = GetNextEligibleDate(
            lastDonationDate,
            options);

        if (!nextEligibleDate.HasValue)
            return false;

        var currentDate = today ?? DateOnly.FromDateTime(DateTime.UtcNow);

        return currentDate < nextEligibleDate.Value;
    }
}