
namespace LifeLink.Application.Options;

public class PasswordResetOptions
{
    public const string SectionName = "PasswordReset";

    public string FrontendBaseUrl { get; set; } =
        "https://localhost:5173";

    public int TokenLifetimeMinutes { get; set; } = 15;
}
