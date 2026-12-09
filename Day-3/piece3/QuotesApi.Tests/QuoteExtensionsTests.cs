using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using QuotesApi;

namespace QuotesApi.Tests;

public class QuoteExtensionsTests
{
    [Theory]
    [InlineData("/api/quotes?page=0", "page")]
    [InlineData("/api/quotes?size=0", "size")]
    [InlineData("/api/quotes?size=101", "size")]
    public async Task GetQuotes_WithInvalidPagination_ReturnsValidationProblem(
        string path,
        string field)
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.GetProperty("errors").TryGetProperty(field, out _).Should().BeTrue();
    }

    [Theory]
    [InlineData("/api/quotes")]
    [InlineData("/api/quotes?page=1&size=1")]
    [InlineData("/api/quotes?page=1&size=100")]
    public async Task GetQuotes_WithValidPagination_ReturnsOk(string path)
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData(null, "Some text", "author")]
    [InlineData("Some author", null, "text")]
    public async Task PostQuote_WithInvalidFields_ReturnsValidationProblem(
        string? author,
        string? text,
        string field)
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/quotes")
        {
            Content = JsonContent.Create(new CreateQuoteRequest(author, text))
        };
        request.Headers.Add(TestAuthHandler.UserIdHeader, "test-user");
        request.Headers.Add(TestAuthHandler.ScopesHeader, "quotes.write");

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.GetProperty("errors").TryGetProperty(field, out _).Should().BeTrue();
    }
}
