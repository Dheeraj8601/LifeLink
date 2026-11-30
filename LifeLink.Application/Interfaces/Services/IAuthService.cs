
using LifeLink.Application.DTOs.Auth;

namespace LifeLink.Application.Interfaces.Services;

public interface IAuthService
{
    Task<LoginResult?> LoginAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default);

    Task RequestPasswordResetAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task<bool> ResetPasswordAsync(
        string token,
        string newPassword,
        CancellationToken cancellationToken = default);
}
