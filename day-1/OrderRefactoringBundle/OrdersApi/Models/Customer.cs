namespace OrdersApi.Models;

public sealed class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = "US";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
