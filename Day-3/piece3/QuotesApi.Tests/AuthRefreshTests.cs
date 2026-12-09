using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuotesApi.Auth;
using QuotesApi.Data;

namespace QuotesApi.Tests;

public class AuthRefreshTests
{
    [Fact]
    public async Task RefreshToken_ReusingRotatedToken_Returns401AndRevokesWholeFamily()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var tokenA = await LoginAsync(client);

        var tokenB = await RotateAsync(client, tokenA);

        using var replayA = await client.PostAsJsonAsync(
            "/api/auth/refresh", new RefreshRequest(tokenA));

        Assert.Equal(HttpStatusCode.Unauthorized, replayA.StatusCode);

        using var useB = await client.PostAsJsonAsync(
            "/api/auth/refresh", new RefreshRequest(tokenB));

        Assert.Equal(HttpStatusCode.Unauthorized, useB.StatusCode);

        await AssertSingleFamilyFullyRevokedAsync(factory);
    }

    private static async Task<string> LoginAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("test@example.com", "TestPassword123!"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadRefreshTokenAsync(response);
    }

    private static async Task<string> RotateAsync(
        HttpClient client,
        string refreshToken)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/auth/refresh", new RefreshRequest(refreshToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadRefreshTokenAsync(response);
    }

    private static async Task<string> ReadRefreshTokenAsync(
        HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("refresh_token").GetString()!;
    }

    private static async Task AssertSingleFamilyFullyRevokedAsync(
        TestWebApplicationFactory factory)
    {
        using var scope = factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<QuotesDbContext>();

        var tokens = await db.RefreshTokens.ToListAsync();

        Assert.Equal(2, tokens.Count);
        Assert.Single(tokens.Select(t => t.FamilyId).Distinct());
        Assert.All(tokens, t => Assert.NotNull(t.RevokedAt));
    }
}
