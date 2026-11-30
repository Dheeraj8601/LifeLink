
using System.Security.Cryptography;
using System.Text;
using LifeLink.Application.DTOs.Auth;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Security;
using LifeLink.Application.Interfaces.Services;
using LifeLink.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LifeLink.Application.Services;

public class AuthService : IAuthService
{
    private readonly IAuthRepository _authRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IEmailService _emailService;
    private readonly PasswordResetOptions _resetOptions;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IAuthRepository authRepository,
        IPasswordHasher passwordHasher,
        IEmailService emailService,
        IOptions<PasswordResetOptions> resetOptions,
        ILogger<AuthService> logger)
    {
        _authRepository = authRepository;
        _passwordHasher = passwordHasher;
        _emailService = emailService;
        _resetOptions = resetOptions.Value;
        _logger = logger;
    }

    public async Task<LoginResult?> LoginAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        var email = command.Email.Trim().ToLowerInvariant();

        var user = await _authRepository.GetUserByEmailAsync(
            email,
            cancellationToken);

        if (user is null || !user.IsActive)
            return null;

        var isPasswordValid = _passwordHasher.VerifyPassword(
            command.Password,
            user.PasswordHash);

        if (!isPasswordValid)
            return null;

        return new LoginResult
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role
        };
    }

    public async Task RequestPasswordResetAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        email = email.Trim().ToLowerInvariant();

        var user = await _authRepository.GetUserByEmailAsync(
            email,
            cancellationToken);

        // Return the same result for unknown and inactive accounts.
        if (user is null || !user.IsActive)
            return;

        var rawToken = WebEncodersToken();

        var tokenHash = HashToken(rawToken);

        var expiresAt = DateTime.UtcNow.AddMinutes(
            _resetOptions.TokenLifetimeMinutes);

        await _authRepository.SetPasswordResetTokenAsync(
            user.Id,
            tokenHash,
            expiresAt,
            cancellationToken);

        var resetUrl =
            $"{_resetOptions.FrontendBaseUrl.TrimEnd('/')}" +
            $"/reset-password?token={Uri.EscapeDataString(rawToken)}";

        var safeName = System.Net.WebUtility.HtmlEncode(user.FullName);
        var safeResetUrl = System.Net.WebUtility.HtmlEncode(resetUrl);

        var htmlBody = $"""
            <!DOCTYPE html>
            <html>
            <body style="font-family:Arial,sans-serif;color:#333;">
                <div style="max-width:600px;margin:auto;padding:24px;">
                    <h2 style="color:#dc3545;">LifeLink Password Reset</h2>

                    <p>Hello {safeName},</p>

                    <p>
                        We received a request to reset your LifeLink account
                        password.
                    </p>

                    <p>
                        Click the button below to choose a new password.
                    </p>

                    <p style="margin:30px 0;">
                        <a href="{safeResetUrl}"
                           style="background:#dc3545;color:white;
                                  padding:12px 22px;text-decoration:none;
                                  border-radius:6px;">
                            Reset Password
                        </a>
                    </p>

                    <p>
                        This link expires in
                        {_resetOptions.TokenLifetimeMinutes} minutes
                        and can only be used once.
                    </p>

                    <p>
                        If you did not request this change, you can safely
                        ignore this email.
                    </p>

                    <p>Regards,<br/>LifeLink Team</p>
                </div>
            </body>
            </html>
            """;

        try
        {
            await _emailService.SendEmailAsync(
                user.Email,
                "Reset your LifeLink password",
                htmlBody,
                cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to send password reset email to user {UserId}.",
                user.Id);

            // Avoid revealing whether an email address exists.
            // Remove the unused token if email delivery fails.
            // A new request can generate another token.
            throw;
        }
    }

    public async Task<bool> ResetPasswordAsync(
        string token,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token) ||
            string.IsNullOrWhiteSpace(newPassword))
        {
            return false;
        }

        var tokenHash = HashToken(token);

        var newPasswordHash = _passwordHasher.HashPassword(
            newPassword);

        return await _authRepository.ResetPasswordAsync(
            tokenHash,
            newPasswordHash,
            DateTime.UtcNow,
            cancellationToken);
    }

    private static string WebEncodersToken()
    {
        var tokenBytes = RandomNumberGenerator.GetBytes(32);

        return Convert.ToBase64String(tokenBytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string HashToken(string token)
    {
        var tokenBytes = Encoding.UTF8.GetBytes(token);
        var hashBytes = SHA256.HashData(tokenBytes);

        return Convert.ToHexString(hashBytes);
    }
}
