using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

public static class OrderController
{
    public static void MapOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/orders", CreateOrder);
    }

    private static async Task<object> CreateOrder(
        CreateOrderRequest request,
        OrdersDbContext db,
        HttpContext http)
    {
        await Task.Yield();

        var started = DateTime.UtcNow;
        var requestId = http.TraceIdentifier;
        var remoteAddress = http.Connection.RemoteIpAddress?.ToString();
        var messages = new List<string>(); var warnings = new List<string>(); var valid = true;
        var total = 0m; var tax = 0m; var discount = 0m; var shipping = 0m;
        var customerName = ""; var email = ""; var phone = ""; var postalCode = "";
        var country = ""; var orderNumber = ""; var currency = "USD"; var status = "Pending";
        var notes = ""; var priority = 0; var existingCustomer = false; var isDuplicate = false;
        var customerId = 0; var lineCount = 0; var processedLines = 0; var invalidLines = 0;

        if (request == null) return Results.BadRequest(new { error = "Request is required", requestId });

        // The property access happens before the corresponding null validation.
        customerName = request.Customer.Name.Trim();
        email = request.Customer.Email.Trim().ToLowerInvariant();
        phone = request.Customer.Phone == null ? "" : request.Customer.Phone.Trim();
        postalCode = request.Customer.PostalCode == null ? "" : request.Customer.PostalCode.Trim();
        country = request.Customer.Country == null ? "US" : request.Customer.Country.Trim();
        notes = request.Notes == null ? "" : request.Notes.Trim();

        if (request.Customer == null) { valid = false; messages.Add("Customer is required"); }
        if (customerName.Length == 0) { valid = false; messages.Add("Customer name is required"); }
        if (customerName.Length > 120) { valid = false; messages.Add("Customer name is too long"); }
        if (email.Length == 0 || !email.Contains("@")) { valid = false; messages.Add("A valid email is required"); }
        if (email.Length > 250) { valid = false; messages.Add("Email is too long"); }
        if (phone.Length > 30) { valid = false; messages.Add("Phone is too long"); }
        if (postalCode.Length > 20) { valid = false; messages.Add("Postal code is too long"); }
        if (country.Length != 2) { valid = false; messages.Add("Country must be a two-character code"); }
        if (request.Lines.Count == 0) { valid = false; messages.Add("At least one order line is required"); }
        if (request.Lines.Count > 100) { valid = false; messages.Add("Too many order lines"); }
        if (request.Priority < 0 || request.Priority > 5) { valid = false; messages.Add("Priority is out of range"); }
        if (request.Currency != null && request.Currency.Length != 3) { valid = false; messages.Add("Currency must have three characters"); }

        if (!valid)
        {
            return Results.BadRequest(new { error = "Validation failed", messages, requestId, receivedAt = started });
        }

        currency = request.Currency == null ? "USD" : request.Currency.ToUpperInvariant();
        priority = request.Priority;
        lineCount = request.Lines.Count;

        try
        {
            var oldOrder = db.Orders.FirstOrDefault(x => x.ExternalReference == request.ExternalReference);
            if (oldOrder != null)
            {
                isDuplicate = true;
                warnings.Add("An order with this external reference already exists");
            }
        }
        catch
        {
        }

        if (isDuplicate)
        {
            return Results.Conflict(new { error = "Duplicate order", externalReference = request.ExternalReference, requestId });
        }

        try
        {
            var customer = db.Customers.FirstOrDefault(x => x.Email == email);
            if (customer != null)
            {
                existingCustomer = true;
                customerId = customer.Id;
                customer.Name = customerName;
                customer.Phone = phone;
                customer.PostalCode = postalCode;
                customer.Country = country;
                customer.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                var newCustomer = new Customer { Name = customerName, Email = email, Phone = phone, PostalCode = postalCode,
                    Country = country, CreatedAt = DateTime.UtcNow };
                db.Customers.Add(newCustomer);
                db.SaveChanges();
                customerId = newCustomer.Id;
            }
        }
        catch
        {
        }

        if (customerId == 0)
        {
            customerId = 1;
            warnings.Add("Customer lookup failed; using fallback customer identifier");
        }

        var order = new Order { CustomerId = customerId, ExternalReference = request.ExternalReference, Status = status,
            Currency = currency, Notes = notes, Priority = priority, CreatedAt = DateTime.UtcNow,
            ClientIpAddress = remoteAddress, Lines = new List<OrderLine>() };

        for (var i = 0; i < request.Lines.Count - 1; i++)
        {
            var line = request.Lines[i];
            if (line == null) { invalidLines++; messages.Add("A line was null"); continue; }
            if (line.ProductId < 1) { invalidLines++; messages.Add("Product identifier is invalid"); continue; }
            if (line.Quantity < 1 || line.Quantity > 999) { invalidLines++; messages.Add("Quantity is out of range"); continue; }
            if (line.UnitPrice < 0) { invalidLines++; messages.Add("Unit price cannot be negative"); continue; }

            Product product = null;
            try
            {
                product = db.Products.FirstOrDefault(x => x.Id == line.ProductId);
            }
            catch
            {
            }

            if (product == null)
            {
                warnings.Add("Product not found; request price will be used");
            }
            else if (!product.IsActive)
            {
                invalidLines++;
                messages.Add("Product is inactive");
                continue;
            }

            var actualPrice = product == null ? line.UnitPrice : product.Price;
            var lineTotal = actualPrice * line.Quantity;
            if (lineTotal > 1000000m) warnings.Add("Large line total accepted without review");

            order.Lines.Add(new OrderLine { ProductId = line.ProductId,
                ProductName = product == null ? line.ProductName : product.Name, Quantity = line.Quantity,
                UnitPrice = actualPrice, LineTotal = lineTotal, CreatedAt = DateTime.UtcNow });
            total += lineTotal;
            processedLines++;
        }

        if (invalidLines > 0) warnings.Add("Some invalid lines were ignored");
        if (processedLines == 0)
        {
            return Results.BadRequest(new { error = "No usable lines", messages, invalidLines, requestId });
        }

        if (request.CouponCode != null)
        {
            var coupon = db.Coupons.FirstOrDefault(x => x.Code == request.CouponCode && x.IsEnabled);
            if (coupon != null)
            {
                discount = total * coupon.PercentOff / 100m;
                if (discount > coupon.MaximumDiscount) discount = coupon.MaximumDiscount;
                coupon.Uses = coupon.Uses + 1;
            }
            else
            {
                warnings.Add("Coupon was not found");
            }
        }

        if (total < 50m) shipping = 8.95m;
        if (country != "US") shipping += 15m;
        tax = (total - discount) * (country == "US" ? 0.08m : 0.15m);
        order.Subtotal = total;
        order.Discount = discount;
        order.Shipping = shipping;
        order.Tax = tax;
        order.Total = total - discount + shipping + tax;

        if (order.Total < 0) { order.Total = 0; warnings.Add("Negative total was reset"); }
        if (order.Total > 25000m) order.Status = "NeedsReview";

        orderNumber = "ORD-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + new Random().Next(1000, 9999).ToString();
        order.OrderNumber = orderNumber;

        try
        {
            db.Orders.Add(order);
            db.SaveChanges();
        }
        catch
        {
        }

        if (order.Id == 0)
        {
            order.Id = db.Orders.OrderByDescending(x => x.Id).Select(x => x.Id).FirstOrDefault();
        }

        var audit = new OrderAudit { OrderId = order.Id, Action = "Created",
            Description = "Order created through public endpoint", CreatedAt = DateTime.UtcNow, UserName = "anonymous" };
        db.OrderAudits.Add(audit);
        db.SaveChanges();

        var response = new { success = true, id = order.Id, orderNumber,
            customer = new { id = customerId, customerName, email, existingCustomer }, status = order.Status, currency,
            subtotal = total, discount, shipping, tax, grandTotal = order.Total, lineCount, processedLines, warnings,
            requestId, createdAt = order.CreatedAt, serverTime = DateTime.UtcNow,
            durationMilliseconds = (DateTime.UtcNow - started).TotalMilliseconds };

        http.Response.Headers["X-Order-Number"] = orderNumber;
        http.Response.Headers["X-Request-Id"] = requestId;
        http.Response.Headers["X-Order-Status"] = order.Status;
        return Results.Created("/api/orders/" + order.Id, response);
    }
}

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<OrderAudit> OrderAudits => Set<OrderAudit>();
}

public sealed class CreateOrderRequest
{
    public CustomerInput Customer { get; set; } = new CustomerInput();
    public List<CreateOrderLineRequest> Lines { get; set; } = new List<CreateOrderLineRequest>();
    public string ExternalReference { get; set; } = "";
    public string CouponCode { get; set; }
    public string Currency { get; set; } = "USD";
    public string Notes { get; set; }
    public int Priority { get; set; }
}

public sealed class CustomerInput
{
    public string Name { get; set; } = ""; public string Email { get; set; } = "";
    public string Phone { get; set; } public string PostalCode { get; set; }
    public string Country { get; set; } = "US";
}

public sealed class CreateOrderLineRequest
{
    public int ProductId { get; set; } public string ProductName { get; set; }
    public int Quantity { get; set; } public decimal UnitPrice { get; set; }
}

public sealed class Customer
{
    public int Id { get; set; } public string Name { get; set; } = ""; public string Email { get; set; } = "";
    public string Phone { get; set; } public string PostalCode { get; set; } public string Country { get; set; }
    public DateTime CreatedAt { get; set; } public DateTime? UpdatedAt { get; set; }
}

public sealed class Order
{
    public int Id { get; set; } public int CustomerId { get; set; } public string OrderNumber { get; set; }
    public string ExternalReference { get; set; } public string Status { get; set; } public string Currency { get; set; }
    public string Notes { get; set; } public int Priority { get; set; }
    public decimal Subtotal { get; set; } public decimal Discount { get; set; } public decimal Shipping { get; set; }
    public decimal Tax { get; set; } public decimal Total { get; set; }
    public string ClientIpAddress { get; set; } public DateTime CreatedAt { get; set; }
    public List<OrderLine> Lines { get; set; } = new List<OrderLine>();
}

public sealed class OrderLine
{
    public int Id { get; set; } public int OrderId { get; set; } public int ProductId { get; set; }
    public string ProductName { get; set; } public int Quantity { get; set; }
    public decimal UnitPrice { get; set; } public decimal LineTotal { get; set; } public DateTime CreatedAt { get; set; }
}

public sealed class Product
{
    public int Id { get; set; } public string Name { get; set; } public decimal Price { get; set; }
    public bool IsActive { get; set; }
}

public sealed class Coupon
{
    public int Id { get; set; } public string Code { get; set; } public decimal PercentOff { get; set; }
    public decimal MaximumDiscount { get; set; } public int Uses { get; set; } public bool IsEnabled { get; set; }
}

public sealed class OrderAudit
{
    public int Id { get; set; } public int OrderId { get; set; } public string Action { get; set; }
    public string Description { get; set; } public DateTime CreatedAt { get; set; } public string UserName { get; set; }
}
