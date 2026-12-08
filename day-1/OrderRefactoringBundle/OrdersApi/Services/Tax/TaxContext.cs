namespace OrdersApi.Services.Tax;

/// <summary>
/// Inputs a tax strategy may use to calculate the tax for an order.
/// </summary>
public sealed record TaxContext(
    string Country,
    string PostalCode,
    decimal Subtotal,
    decimal Discount);
