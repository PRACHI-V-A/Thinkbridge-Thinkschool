using OrdersApi.Services.Tax;
using OrdersApi.Services.Tax.Strategies;

namespace OrdersApi.Tests;

public sealed class TaxCalculatorTests
{
    private static TaxCalculator CreateCalculator(params ITaxStrategy[] extraStrategies) =>
        new([new UsTaxStrategy(), .. extraStrategies], new DefaultTaxStrategy());

    private static TaxContext Context(string country, decimal subtotal, decimal discount = 0m) =>
        new(country, PostalCode: string.Empty, subtotal, discount);

    [Fact]
    public void Calculate_UsOrder_IsTaxedAtEightPercent()
    {
        var tax = CreateCalculator().Calculate(Context("US", subtotal: 40m));

        Assert.Equal(3.20m, tax);
    }

    [Fact]
    public void Calculate_UnknownCountry_FallsBackToFifteenPercent()
    {
        var tax = CreateCalculator().Calculate(Context("FR", subtotal: 100m));

        Assert.Equal(15m, tax);
    }

    [Theory]
    [InlineData("US", 100, 20, 6.40)]   // (100 - 20) * 0.08
    [InlineData("FR", 100, 20, 12.00)]  // (100 - 20) * 0.15
    public void Calculate_SubtractsDiscountBeforeApplyingTax(
        string country, decimal subtotal, decimal discount, decimal expectedTax)
    {
        var tax = CreateCalculator().Calculate(Context(country, subtotal, discount));

        Assert.Equal(expectedTax, tax);
    }

    [Fact]
    public void Calculate_NewlyRegisteredStrategy_IsSelectedWithoutChangingCalculator()
    {
        var calculator = CreateCalculator(new FakeIndiaTaxStrategy());

        var tax = calculator.Calculate(Context("IN", subtotal: 100m));

        Assert.Equal(18m, tax);
    }

    [Fact]
    public void Calculate_NewlyRegisteredStrategy_DoesNotAffectOtherCountries()
    {
        var calculator = CreateCalculator(new FakeIndiaTaxStrategy());

        Assert.Equal(8m, calculator.Calculate(Context("US", subtotal: 100m)));
        Assert.Equal(15m, calculator.Calculate(Context("FR", subtotal: 100m)));
    }

    [Fact]
    public void Constructor_DuplicateCountryCode_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => CreateCalculator(new UsTaxStrategy()));

        Assert.Contains("US", exception.Message);
    }

    private sealed class FakeIndiaTaxStrategy : ITaxStrategy
    {
        public string CountryCode => "IN";

        public decimal CalculateTax(TaxContext context) =>
            (context.Subtotal - context.Discount) * 0.18m;
    }
}
