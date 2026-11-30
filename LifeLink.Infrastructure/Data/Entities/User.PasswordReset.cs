
namespace LifeLink.Infrastructure.Data.Entities;

public partial class User
{
    public string? PasswordResetTokenHash { get; set; }

    public DateTime? PasswordResetTokenExpiresAt { get; set; }
}
