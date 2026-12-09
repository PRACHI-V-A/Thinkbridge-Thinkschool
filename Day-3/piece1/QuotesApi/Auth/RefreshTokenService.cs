
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using QuotesApi.Data;
using QuotesApi.Models;

namespace QuotesApi.Auth;

public class RefreshTokenService
{
    private readonly QuotesDbContext _db;
    private readonly IConfiguration _configuration;
    private readonly ILogger<RefreshTokenService> _logger;

    public RefreshTokenService(
        QuotesDbContext db,
        IConfiguration configuration,
        ILogger<RefreshTokenService> logger)
    {
        _db = db;
        _configuration = configuration;
        _logger = logger;
    }

    private static string GenerateRawToken()
    {
        return Convert.ToBase64String(
            RandomNumberGenerator.GetBytes(64));
    }

    private static string HashToken(string token)
    {
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    public async Task<string> CreateAsync(
        User user,
        CancellationToken cancellationToken)
    {
        var rawToken = GenerateRawToken();
        var hash = HashToken(rawToken);

        var days = _configuration.GetValue<int>(
            "Jwt:RefreshTokenDays");

        var refreshToken = new RefreshToken(
            user.Id,
            hash,
            DateTime.UtcNow.AddDays(days),
            Guid.NewGuid());

        _db.RefreshTokens.Add(refreshToken);
        await _db.SaveChangesAsync(cancellationToken);

        return rawToken;
    }

    public async Task<(User? User, string? RefreshToken)> RotateAsync(
        string rawToken,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        var hash = HashToken(rawToken);

        var oldToken = await _db.RefreshTokens
            .Include(x => x.User)
            .FirstOrDefaultAsync(
                x => x.TokenHash == hash,
                cancellationToken);

        if (oldToken is null)
{
    _logger.LogWarning("Refresh token lookup failed: token not found.");
    await transaction.RollbackAsync(cancellationToken);
    return (null, null);
}

_logger.LogInformation(
    "Refresh token found. Revoked: {Revoked}, Expired: {Expired}",
    oldToken.IsRevoked,
    oldToken.IsExpired);

        if (oldToken.IsRevoked)
        {
            if (oldToken.ReplacedByToken is not null)
            {
                var family = await _db.RefreshTokens
                    .Where(x => x.FamilyId == oldToken.FamilyId)
                    .ToListAsync(cancellationToken);

                foreach (var token in family)
                    token.Revoke();

                _logger.LogWarning(
                    "Refresh token reuse detected for family {FamilyId}",
                    oldToken.FamilyId);

                await _db.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return (null, null);
        }

        if (oldToken.IsExpired)
        {
            oldToken.Revoke();
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return (null, null);
        }

        var newRawToken = GenerateRawToken();
        var newHash = HashToken(newRawToken);

        var days = _configuration.GetValue<int>(
            "Jwt:RefreshTokenDays");

        var newToken = new RefreshToken(
            oldToken.UserId,
            newHash,
            DateTime.UtcNow.AddDays(days),
            oldToken.FamilyId);

        oldToken.Revoke(newHash);

        _db.RefreshTokens.Add(newToken);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return (oldToken.User, newRawToken);
    }

    public async Task<bool> RevokeAsync(
        string rawToken,
        CancellationToken cancellationToken)
    {
        var hash = HashToken(rawToken);

        var token = await _db.RefreshTokens
            .FirstOrDefaultAsync(
                x => x.TokenHash == hash,
                cancellationToken);

        if (token is null || token.IsRevoked)
            return false;

        token.Revoke();

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
