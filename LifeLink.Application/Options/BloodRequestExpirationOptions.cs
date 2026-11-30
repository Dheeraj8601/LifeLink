
namespace LifeLink.Application.Options;

public class BloodRequestExpirationOptions
{
    public const string SectionName = "BloodRequestExpiration";

    public int ExpirationHours { get; set; } = 48;

    public int ReminderHoursBeforeExpiration { get; set; } = 6;

    public int ProcessingIntervalMinutes { get; set; } = 5;
}
