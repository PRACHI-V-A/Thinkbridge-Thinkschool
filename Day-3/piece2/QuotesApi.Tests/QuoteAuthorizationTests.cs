using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuotesApi.Data;

namespace QuotesApi.Tests;

public class QuoteAuthorizationTests
{
    private const string QuotesWriteScope = "quotes.write";

    private static readonly TestIdentity UserA = new("user-a", QuotesWriteScope);
    private static readonly TestIdentity UserB = new("user-b", QuotesWriteScope);
    private static readonly TestIdentity UserWithoutScope = new("user-no-scope");

    [Fact]
    public async Task PostQuote_WithoutAuthentication_Returns401()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await PostQuoteAsync(client, identity: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PostQuote_WithoutQuotesWriteScope_Returns403()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await PostQuoteAsync(client, UserWithoutScope);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PostQuote_WithQuotesWriteScope_Returns201_AndPersistsOwnerId()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await PostQuoteAsync(client, UserB);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var quoteId = await ReadIdAsync(response);

        Assert.Equal(UserB.UserId, await GetPersistedOwnerIdAsync(factory, quoteId));
    }

    [Fact]
    public async Task DeleteQuote_ByNonOwner_Returns403_AndQuoteRemains()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var quoteId = await CreateQuoteAsync(client, UserB);

        using var response = await DeleteQuoteAsync(client, quoteId, UserA);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        using var getResponse = await client.GetAsync($"/api/quotes/{quoteId}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task DeleteQuote_ByOwner_Returns204_AndQuoteIsDeleted()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var quoteId = await CreateQuoteAsync(client, UserB);

        Assert.Equal(UserB.UserId, await GetPersistedOwnerIdAsync(factory, quoteId));

        using var response = await DeleteQuoteAsync(client, quoteId, UserB);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var getResponse = await client.GetAsync($"/api/quotes/{quoteId}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    private static Task<HttpResponseMessage> PostQuoteAsync(
        HttpClient client,
        TestIdentity? identity)
        => SendAsync(client, HttpMethod.Post, "/api/quotes", identity,
            JsonContent.Create(new CreateQuoteRequest(
                "Test Author", "Test quote text.")));

    private static Task<HttpResponseMessage> DeleteQuoteAsync(
        HttpClient client,
        int quoteId,
        TestIdentity? identity)
        => SendAsync(client, HttpMethod.Delete,
            $"/api/quotes/{quoteId}", identity, content: null);

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        TestIdentity? identity,
        HttpContent? content)
    {
        using var request = new HttpRequestMessage(method, url)
        {
            Content = content
        };

        identity?.ApplyTo(request.Headers);

        return await client.SendAsync(request);
    }

    private static async Task<int> CreateQuoteAsync(
        HttpClient client,
        TestIdentity identity)
    {
        using var response = await PostQuoteAsync(client, identity);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await ReadIdAsync(response);
    }

    private static async Task<int> ReadIdAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("id").GetInt32();
    }

    private static async Task<string> GetPersistedOwnerIdAsync(
        TestWebApplicationFactory factory,
        int quoteId)
    {
        using var scope = factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<QuotesDbContext>();

        var quote = await db.Quotes.SingleAsync(q => q.Id == quoteId);

        return quote.OwnerId;
    }
}
