namespace OrdersApi.Models;

public sealed class Coupon
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public decimal PercentOff { get; set; }
    public decimal MaximumDiscount { get; set; }
    public int Uses { get; set; }
    public bool IsEnabled { get; set; }
}
