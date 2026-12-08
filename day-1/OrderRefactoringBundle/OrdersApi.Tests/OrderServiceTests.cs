using OrdersApi.DTOs;
using OrdersApi.Exceptions;
using OrdersApi.Models;
using OrdersApi.Repositories;
using OrdersApi.Services;
using OrdersApi.Services.Tax;
using OrdersApi.Services.Tax.Strategies;

namespace OrdersApi.Tests;

public sealed class OrderServiceTests
{
    [Fact]
    public async Task CreateAsync_RejectsMissingCustomer()
    {
        var repository = new FakeOrderRepository();
        var service = new OrderService(repository, CreateTaxCalculator());
        var request = ValidRequest();
        request.Customer = null;

        var exception = await Assert.ThrowsAsync<OrderValidationException>(
            () => service.CreateAsync(request, null, CancellationToken.None));

        Assert.Contains("customer", exception.Errors.Keys);
        Assert.Null(repository.SavedOrder);
    }

    [Fact]
    public async Task CreateAsync_ProcessesEveryOrderLineIncludingTheLast()
    {
        var repository = new FakeOrderRepository();
        repository.Products[10] = new Product { Id = 10, Name = "Keyboard", Price = 20m, IsActive = true };
        repository.Products[11] = new Product { Id = 11, Name = "Mouse", Price = 15m, IsActive = true };
        var service = new OrderService(repository, CreateTaxCalculator());
        var request = ValidRequest();
        request.Lines =
        [
            new CreateOrderLineRequest { ProductId = 10, Quantity = 1, UnitPrice = 0.01m },
            new CreateOrderLineRequest { ProductId = 11, Quantity = 2, UnitPrice = 0.01m }
        ];

        var result = await service.CreateAsync(request, null, CancellationToken.None);

        Assert.Equal(2, result.LineCount);
        Assert.Equal(50m, result.Subtotal);
        Assert.Equal(2, repository.SavedOrder!.Lines.Count);
        Assert.Equal(15m, repository.SavedOrder.Lines[1].UnitPrice);
    }

    [Fact]
    public async Task CreateAsync_RejectsUnknownProductInsteadOfUsingClientPrice()
    {
        var repository = new FakeOrderRepository();
        var service = new OrderService(repository, CreateTaxCalculator());
        var request = ValidRequest();
        request.Lines =
        [
            new CreateOrderLineRequest { ProductId = 999, Quantity = 1, UnitPrice = 0.01m }
        ];

        var exception = await Assert.ThrowsAsync<ProductNotFoundException>(
            () => service.CreateAsync(request, null, CancellationToken.None));

        Assert.Contains("999", exception.Message);
        Assert.Null(repository.SavedOrder);
    }

    private static TaxCalculator CreateTaxCalculator() =>
        new([new UsTaxStrategy()], new DefaultTaxStrategy());

    private static CreateOrderRequest ValidRequest() => new()
    {
        Customer = new CustomerInput
        {
            Name = "Test Customer",
            Email = "customer@example.com",
            Country = "US"
        },
        ExternalReference = "unit-test-order-001",
        Currency = "USD",
        Lines = [new CreateOrderLineRequest { ProductId = 10, Quantity = 1, UnitPrice = 1m }]
    };

    private sealed class FakeOrderRepository : IOrderRepository
    {
        public Dictionary<int, Product> Products { get; } = [];
        public Order? SavedOrder { get; private set; }
        private Customer? _customer;

        public Task<bool> ExternalReferenceExistsAsync(string externalReference, CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<Customer?> GetCustomerByEmailAsync(string email, CancellationToken cancellationToken) =>
            Task.FromResult(_customer);

        public void AddCustomer(Customer customer) => _customer = customer;

        public Task<IReadOnlyDictionary<int, Product>> GetProductsByIdsAsync(
            IEnumerable<int> productIds,
            CancellationToken cancellationToken)
        {
            IReadOnlyDictionary<int, Product> found = Products
                .Where(pair => productIds.Contains(pair.Key))
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            return Task.FromResult(found);
        }

        public Task<Coupon?> GetEnabledCouponAsync(string code, CancellationToken cancellationToken) =>
            Task.FromResult<Coupon?>(null);

        public Task SaveOrderAndAuditAsync(Order order, OrderAudit audit, CancellationToken cancellationToken)
        {
            order.Id = 100;
            audit.OrderId = order.Id;
            SavedOrder = order;
            return Task.CompletedTask;
        }
    }

    // Test: validation rejects orders with negative quantity//
    [Fact]
    public async Task CreateAsync_RejectsNegativeQuantity()
    {
        var repository = new FakeOrderRepository();
        repository.Products[10] = new Product { Id = 10, Name = "Keyboard", Price = 20m, IsActive = true };
        var service = new OrderService(repository, CreateTaxCalculator());
        var request = ValidRequest();
        request.Lines =
        [
            new CreateOrderLineRequest { ProductId = 10, Quantity = -1, UnitPrice = 20m }
        ];

        var exception = await Assert.ThrowsAsync<OrderValidationException>(
            () => service.CreateAsync(request, null, CancellationToken.None));
    }


    // Test: validation rejects orders with zero quantity
    [Fact]
    public async Task CreateAsync_RejectsZeroQuantity()
    {
        var repository = new FakeOrderRepository();
        repository.Products[10] = new Product { Id = 10, Name = "Keyboard", Price = 20m, IsActive = true };
        var service = new OrderService(repository, CreateTaxCalculator());
        var request = ValidRequest();
        request.Lines =
        [
            new CreateOrderLineRequest { ProductId = 10, Quantity = 0, UnitPrice = 20m }
        ];

        await Assert.ThrowsAsync<OrderValidationException>(
            () => service.CreateAsync(request, null, CancellationToken.None));
    }

        // Test: validation rejects orders with quantity above 999
    [Fact]
    public async Task CreateAsync_RejectsQuantityAbove999()
    {
        var repository = new FakeOrderRepository();
        repository.Products[10] = new Product { Id = 10, Name = "Keyboard", Price = 20m, IsActive = true };
        var service = new OrderService(repository, CreateTaxCalculator());
        var request = ValidRequest();
        request.Lines =
        [
            new CreateOrderLineRequest { ProductId = 10, Quantity = 1000, UnitPrice = 20m }
        ];

        await Assert.ThrowsAsync<OrderValidationException>(
            () => service.CreateAsync(request, null, CancellationToken.None));
    }

}
