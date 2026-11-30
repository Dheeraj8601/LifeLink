using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Domain.Entities;
using LifeLink.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LifeLink.Infrastructure.Repositories;

public class AuthRepository : IAuthRepository
{
    private readonly LifeLinkDbContext _context;

    public AuthRepository(LifeLinkDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetUserByEmailAsync(string email,CancellationToken cancellationToken = default)
    {
        var userEntity = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                u => u.Email == email,
                cancellationToken);

        if (userEntity is null)
            return null;

        return new User
        {
            Id = userEntity.Id,
            FullName = userEntity.FullName,
            Email = userEntity.Email,
            PasswordHash = userEntity.PasswordHash,
            PhoneNumber = userEntity.PhoneNumber,
            Role = userEntity.Role,
            IsActive = userEntity.IsActive,
            CreatedAt = userEntity.CreatedAt
        };
    }

    public async Task SetPasswordResetTokenAsync(
        int userId,
        string tokenHash,
        DateTime expiresAt,
        CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(
                u => u.Id == userId,
                cancellationToken);

        if (user is null)
            return;

        user.PasswordResetTokenHash = tokenHash;
        user.PasswordResetTokenExpiresAt = expiresAt;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ResetPasswordAsync(
        string tokenHash,
        string newPasswordHash,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var affectedRows = await _context.Users
            .Where(u =>
                u.PasswordResetTokenHash == tokenHash &&
                u.PasswordResetTokenExpiresAt != null &&
                u.PasswordResetTokenExpiresAt > nowUtc)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        u => u.PasswordHash,
                        newPasswordHash)
                    .SetProperty(
                        u => u.PasswordResetTokenHash,
                        (string?)null)
                    .SetProperty(
                        u => u.PasswordResetTokenExpiresAt,
                        (DateTime?)null),
                cancellationToken);

        return affectedRows == 1;
    }

}