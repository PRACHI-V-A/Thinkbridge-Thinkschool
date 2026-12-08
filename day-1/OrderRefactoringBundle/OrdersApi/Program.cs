using Microsoft.EntityFrameworkCore;
using OrdersApi.Data;
using OrdersApi.Repositories;
using OrdersApi.Services;
using OrdersApi.Services.Tax;
using OrdersApi.Services.Tax.Strategies;
using OrdersApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<OrdersDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("OrdersDb")
        ?? "Data Source=orders.db"));

builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderService, OrderService>();

// Tax strategies: register one ITaxStrategy per country with its own rules.
// DefaultTaxStrategy is the fallback only and is deliberately not an ITaxStrategy.
builder.Services.AddSingleton<ITaxStrategy, UsTaxStrategy>();
builder.Services.AddSingleton<DefaultTaxStrategy>();
builder.Services.AddSingleton<ITaxCalculator, TaxCalculator>();

var app = builder.Build();

app.UseExceptionHandler();
app.MapControllers();

// Creates the local development database. Use EF Core migrations for production deployments.
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
    await db.Database.EnsureCreatedAsync();

    // Small local catalogue so the sample POST can be exercised immediately.
    if (!await db.Products.AnyAsync())
    {
        db.Products.AddRange(
            new Product { Id = 25, Name = "Integration Test Product", Price = 20m, IsActive = true },
            new Product { Id = 26, Name = "Wireless Mouse", Price = 15m, IsActive = true });
        await db.SaveChangesAsync();
    }
}

app.Run();

// Required by WebApplicationFactory<Program> in the integration tests.
public partial class Program { }
