namespace OrdersApi.Services.Tax.Strategies;

/// <summary>United States: 8% of the discounted subtotal.</summary>
public sealed class UsTaxStrategy : ITaxStrategy
{
    private const decimal Rate = 0.08m;

    public string CountryCode => "US";

    public decimal CalculateTax(TaxContext context) =>
        (context.Subtotal - context.Discount) * Rate;
}
