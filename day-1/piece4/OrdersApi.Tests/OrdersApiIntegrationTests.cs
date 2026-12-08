using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrdersApi.Data;
using OrdersApi.DTOs;

namespace OrdersApi.Tests;

public sealed class OrdersApiIntegrationTests
{
    [Fact]
    public async Task PostOrder_CreatesOrderAndPersistsItsLine()
    {
        using var factory = new OrdersApiFactory();
        using var client = factory.CreateClient();
        await factory.SeedProductAsync();

        var request = new CreateOrderRequest
        {
            Customer = new CustomerInput
            {
                Name = "Integration Customer",
                Email = "integration@example.com",
                Phone = "1234567890",
                Country = "US"
            },
            ExternalReference = "integration-order-001",
            Currency = "USD",
            Lines =
            [
                new CreateOrderLineRequest
                {
                    ProductId = 25,
                    Quantity = 2,
                    UnitPrice = 0.01m // Deliberately different; the server must use the catalogue price.
                }
            ]
        };

        var response = await client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(body);
        Assert.Equal(40m, body.Subtotal);
        Assert.Equal(40m, body.Lines[0].LineTotal);
        Assert.NotEqual(0, body.Id);
        Assert.True(response.Headers.Contains("X-Order-Number"));

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var storedOrder = await db.Orders
            .Include(order => order.Lines)
            .SingleAsync(order => order.ExternalReference == "integration-order-001");

        Assert.Single(storedOrder.Lines);
        Assert.Equal(52.15m, storedOrder.Total);
        Assert.Equal(8.95m, body.Shipping);
Assert.Equal(3.20m, body.Tax);
Assert.Equal(52.15m, body.GrandTotal);
        Assert.Equal("Integration Test Product", storedOrder.Lines[0].ProductName);
        Assert.Equal(1, await db.OrderAudits.CountAsync(audit => audit.OrderId == storedOrder.Id));
    }
}
