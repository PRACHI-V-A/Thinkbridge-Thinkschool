
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class OriginalBaselineTests
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public OriginalBaselineTests(
        WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static object ValidRequest(
        string externalReference,
        object[] lines)
    {
        return new
        {
            customer = new
            {
                name = "Test Customer",
                email = "test@example.com",
                phone = "123456",
                postalCode = "411001",
                country = "US"
            },
            lines,
            externalReference,
            priority = 1,
            currency = "USD"
        };
    }

    private static object ValidLine(
        int productId = 1,
        decimal price = 20m)
    {
        return new
        {
            productId,
            productName = "Test Product",
            quantity = 2,
            unitPrice = price
        };
    }

    // TEST 1: Missing customer should be rejected safely.
    [Fact]
    public async Task MissingCustomer_ShouldReturnBadRequest()
    {
        var request = new
        {
            customer = (object?)null,
            lines = new[] { ValidLine() },
            externalReference = "BASELINE-NULL",
            priority = 1,
            currency = "USD"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/orders", request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // TEST 2: A single order line should be processed.
    [Fact]
    public async Task SingleOrderLine_ShouldBeProcessed()
    {
        var request = ValidRequest(
            "BASELINE-SINGLE",
            new[] { ValidLine() });

        var response = await _client.PostAsJsonAsync(
            "/api/orders", request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);
    }

    // TEST 3: Unknown products should be rejected.
    [Fact]
    public async Task UnknownProduct_ShouldBeRejected()
    {
        var request = ValidRequest(
            "BASELINE-UNKNOWN",
            new[]
            {
                ValidLine(productId: 999, price: 1m),
                ValidLine(productId: 1, price: 20m)
            });

        var response = await _client.PostAsJsonAsync(
            "/api/orders", request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // TEST 4: Integration test - all submitted lines
    // should be persisted.
    [Fact]
    public async Task OrderCreation_ShouldPersistAllLines()
    {
        var request = ValidRequest(
            "BASELINE-INTEGRATION",
            new[]
            {
                ValidLine(),
                ValidLine()
            });

        var response = await _client.PostAsJsonAsync(
            "/api/orders", request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        using var scope = _factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<OrdersDbContext>();

        var order = await db.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(
                o => o.ExternalReference == "BASELINE-INTEGRATION");

        Assert.NotNull(order);

        // The original implementation skips the last line.
        Assert.Equal(2, order.Lines.Count);
    }
}
