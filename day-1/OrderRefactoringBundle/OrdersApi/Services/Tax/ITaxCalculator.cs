namespace OrdersApi.Services.Tax;

public interface ITaxCalculator
{
    decimal Calculate(TaxContext context);
}
