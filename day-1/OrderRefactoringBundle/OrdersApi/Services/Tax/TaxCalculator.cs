using OrdersApi.Services.Tax.Strategies;

namespace OrdersApi.Services.Tax;

/// <summary>
/// Selects the tax strategy whose <see cref="ITaxStrategy.CountryCode"/> exactly matches
/// the order's country. The <see cref="DefaultTaxStrategy"/> is used only when no
/// country-specific strategy is registered.
/// </summary>
public sealed class TaxCalculator : ITaxCalculator
{
    private readonly IReadOnlyDictionary<string, ITaxStrategy> _strategiesByCountry;
    private readonly DefaultTaxStrategy _fallback;

    public TaxCalculator(IEnumerable<ITaxStrategy> strategies, DefaultTaxStrategy fallback)
    {
        ArgumentNullException.ThrowIfNull(strategies);
        ArgumentNullException.ThrowIfNull(fallback);

        var lookup = new Dictionary<string, ITaxStrategy>(StringComparer.OrdinalIgnoreCase);
        foreach (var strategy in strategies)
        {
            if (!lookup.TryAdd(strategy.CountryCode, strategy))
            {
                throw new InvalidOperationException(
                    $"More than one tax strategy is registered for country '{strategy.CountryCode}'.");
            }
        }

        _strategiesByCountry = lookup;
        _fallback = fallback;
    }

    public decimal Calculate(TaxContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (_strategiesByCountry.TryGetValue(context.Country, out var strategy))
        {
            return strategy.CalculateTax(context);
        }

        return _fallback.CalculateTax(context);
    }
}
