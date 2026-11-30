namespace LifeLink.Application.Options;

public class DonorCooldownOptions
{
    public const string SectionName = "DonorCooldown";

    public int CooldownDays { get; set; } = 90;
}