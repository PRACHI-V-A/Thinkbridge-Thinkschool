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

    public RefreshTokenService(
        QuotesDbContext db,
        IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    public async Task<string> CreateAsync(
        User user,
        CancellationToken cancellationToken)
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);
        var refreshToken = Convert.ToBase64String(randomBytes);

        var tokenHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));

        var expiryDays = _configuration.GetValue<int>(
            "Jwt:RefreshTokenDays");

        var entity = new RefreshToken(
            user.Id,
            tokenHash,
            DateTime.UtcNow.AddDays(expiryDays));

        _db.RefreshTokens.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return refreshToken;
    }
}