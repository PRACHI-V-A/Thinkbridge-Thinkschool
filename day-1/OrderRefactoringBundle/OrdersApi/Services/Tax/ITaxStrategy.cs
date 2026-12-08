namespace OrdersApi.Services.Tax;

/// <summary>
/// Tax rule for a single country. Add a new implementation and register it
/// in Program.cs to support a new country; no other code needs to change.
/// </summary>
public interface ITaxStrategy
{
    /// <summary>ISO country code this strategy applies to, e.g. "US".</summary>
    string CountryCode { get; }

    decimal CalculateTax(TaxContext context);
}
