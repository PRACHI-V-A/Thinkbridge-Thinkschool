namespace OrdersApi.Services.Tax.Strategies;

/// <summary>
/// Fallback for any country without its own strategy: 15% of the discounted subtotal.
/// It is not registered as an <see cref="ITaxStrategy"/>, so it never matches a
/// country code; <see cref="TaxCalculator"/> uses it only when nothing else matches.
/// </summary>
public sealed class DefaultTaxStrategy
{
    private const decimal Rate = 0.15m;

    public decimal CalculateTax(TaxContext context) =>
        (context.Subtotal - context.Discount) * Rate;
}
