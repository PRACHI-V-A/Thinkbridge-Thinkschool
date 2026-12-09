using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuotesApi.Common;
using QuotesApi.Collections;
using QuotesApi.Data;
using QuotesApi.Models;

namespace QuotesApi.Tests;

public class CollectionExtensionsTests
{
    [Theory]
    [InlineData("", 1)]
    [InlineData("Valid name", 0)]
    public async Task CreateCollection_WithInvalidValues_ReturnsValidationProblem(
        string name,
        int ownerId)
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/collections", new CreateCollectionRequest(name, ownerId));
        using var body = await response.Content.ReadFromJsonAsync<JsonDocument>();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body!.RootElement.GetProperty("errors")
            .TryGetProperty("collection", out _).Should().BeTrue();
    }

    [Fact]
    public async Task AddItem_UsesInjectedFakeClockAndPersistsTimestamp()
    {
        var fixedTime = new DateTimeOffset(
            2026, 12, 9, 10, 30, 0, TimeSpan.Zero);
        var clock = new FakeClock { UtcNow = fixedTime };
        await using var factory = new TestWebApplicationFactory(
            useBlockingCollectionRepository: false,
            clockOverride: clock);
        using var client = factory.CreateClient();

        int collectionId;
        int quoteId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuotesDbContext>();
            var collection = new Collection("Clock collection", 1);
            var quote = Quote.Create("Author", "Quote text", "owner-1").Value!;

            db.Collections.Add(collection);
            db.Quotes.Add(quote);
            await db.SaveChangesAsync();
            collectionId = collection.Id;
            quoteId = quote.Id;
        }

        using var response = await client.PostAsJsonAsync(
            $"/api/collections/{collectionId}/items",
            new AddQuoteRequest(quoteId));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var verificationScope = factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider
            .GetRequiredService<QuotesDbContext>();
        var persisted = await verificationDb.Collections
            .Include(collection => collection.Items)
            .SingleAsync(collection => collection.Id == collectionId);

        persisted.Items.Should().ContainSingle()
            .Which.AddedAt.Should().Be(fixedTime);
    }
}
