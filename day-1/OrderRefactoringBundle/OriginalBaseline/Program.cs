using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<OrdersDbContext>(options =>
    options.UseSqlite("Data Source=original-baseline.db"));

var app = builder.Build();

// Create the database for our temporary test.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
    db.Database.EnsureCreated();

    // Seed a customer, product and coupon.
    if (!db.Customers.Any())
    {
        db.Customers.Add(new Customer
{
    Id = 1,
    Name = "Test Customer",
    Email = "test@example.com",
    Phone = "123456",
    PostalCode = "411001",
    Country = "US"
});

        db.Products.Add(new Product
        {
            Id = 1,
            Name = "Test Product",
            Price = 20m,
            IsActive = true
        });

        db.SaveChanges();
    }
}

app.MapOrderEndpoints();

app.Run();

public partial class Program { }