namespace OrdersApi.DTOs;

public sealed class CreateOrderRequest
{
    public CustomerInput? Customer { get; set; }
    public List<CreateOrderLineRequest?>? Lines { get; set; } = [];
    public string? ExternalReference { get; set; }
    public string? CouponCode { get; set; }
    public string? Currency { get; set; } = "USD";
    public string? Notes { get; set; }
    public int Priority { get; set; }
}

public sealed class CustomerInput
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? PostalCode { get; set; }
    public string? Country { get; set; } = "US";
}

public sealed class CreateOrderLineRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }

    // Kept for compatibility with the original request shape. The server never trusts this value.
    public decimal UnitPrice { get; set; }
}
