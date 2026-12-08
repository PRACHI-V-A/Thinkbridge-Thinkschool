using OrdersApi.DTOs;
using OrdersApi.Exceptions;
using OrdersApi.Models;
using OrdersApi.Repositories;
using OrdersApi.Services.Tax;

namespace OrdersApi.Services;

public sealed class OrderService(IOrderRepository repository, ITaxCalculator taxCalculator) : IOrderService
{
    public async Task<OrderResponse> CreateAsync(
        CreateOrderRequest request,
        string? clientIpAddress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(request);

        var externalReference = request.ExternalReference!.Trim();
        if (await repository.ExternalReferenceExistsAsync(externalReference, cancellationToken))
        {
            throw new DuplicateOrderException(externalReference);
        }

        var customerInput = request.Customer!;
        var customerName = customerInput.Name!.Trim();
        var email = customerInput.Email!.Trim().ToLowerInvariant();
        var phone = customerInput.Phone?.Trim() ?? string.Empty;
        var postalCode = customerInput.PostalCode?.Trim() ?? string.Empty;
        var country = string.IsNullOrWhiteSpace(customerInput.Country)
            ? "US"
            : customerInput.Country.Trim().ToUpperInvariant();

        var customer = await repository.GetCustomerByEmailAsync(email, cancellationToken);
        if (customer is null)
        {
            customer = new Customer
            {
                Name = customerName,
                Email = email,
                Phone = phone,
                PostalCode = postalCode,
                Country = country,
                CreatedAt = DateTime.UtcNow
            };
            repository.AddCustomer(customer);
        }
        else
        {
            customer.Name = customerName;
            customer.Phone = phone;
            customer.PostalCode = postalCode;
            customer.Country = country;
            customer.UpdatedAt = DateTime.UtcNow;
        }

        var requestedLines = request.Lines!.Select(line => line!).ToList();
        var products = await repository.GetProductsByIdsAsync(
            requestedLines.Select(line => line.ProductId),
            cancellationToken);

        foreach (var line in requestedLines)
        {
            if (!products.TryGetValue(line.ProductId, out var product))
            {
                throw new ProductNotFoundException(line.ProductId);
            }

            if (!product.IsActive)
            {
                throw new OrderValidationException(new Dictionary<string, string[]>
                {
                    [$"lines[{line.ProductId}]"] = ["The selected product is inactive."]
                });
            }
        }

        var currency = string.IsNullOrWhiteSpace(request.Currency)
            ? "USD"
            : request.Currency.Trim().ToUpperInvariant();
        var warnings = new List<string>();
        var orderLines = new List<OrderLine>();
        var subtotal = 0m;

        foreach (var line in requestedLines)
        {
            var product = products[line.ProductId];
            var lineTotal = product.Price * line.Quantity;
            if (lineTotal > 1_000_000m)
            {
                warnings.Add($"Large line total for product {product.Id} accepted without review.");
            }

            orderLines.Add(new OrderLine
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = line.Quantity,
                UnitPrice = product.Price,
                LineTotal = lineTotal,
                CreatedAt = DateTime.UtcNow
            });
            subtotal += lineTotal;
        }

        var discount = 0m;
        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            var coupon = await repository.GetEnabledCouponAsync(
                request.CouponCode.Trim(), cancellationToken);
            if (coupon is null)
            {
                warnings.Add("Coupon was not found or is disabled.");
            }
            else
            {
                discount = Math.Min(subtotal * coupon.PercentOff / 100m, coupon.MaximumDiscount);
                coupon.Uses++;
            }
        }

        var shipping = subtotal < 50m ? 8.95m : 0m;
        if (country != "US")
        {
            shipping += 15m;
        }

        var tax = taxCalculator.Calculate(new TaxContext(country, postalCode, subtotal, discount));
        var total = Math.Max(0m, subtotal - discount + shipping + tax);
        var order = new Order
        {
            Customer = customer,
            ExternalReference = externalReference,
            OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..25],
            Status = total > 25_000m ? "NeedsReview" : "Pending",
            Currency = currency,
            Notes = request.Notes?.Trim() ?? string.Empty,
            Priority = request.Priority,
            Subtotal = subtotal,
            Discount = discount,
            Shipping = shipping,
            Tax = tax,
            Total = total,
            ClientIpAddress = clientIpAddress,
            CreatedAt = DateTime.UtcNow,
            Lines = orderLines
        };

        var audit = new OrderAudit
        {
            Order = order,
            Action = "Created",
            Description = "Order created through public endpoint",
            CreatedAt = DateTime.UtcNow,
            UserName = "anonymous"
        };

        await repository.SaveOrderAndAuditAsync(order, audit, cancellationToken);

        var responseLines = order.Lines
            .Select(line => new OrderLineResponse(
                line.ProductId,
                line.ProductName,
                line.Quantity,
                line.UnitPrice,
                line.LineTotal))
            .ToList();

        return new OrderResponse(
            order.Id,
            order.OrderNumber,
            order.Status,
            order.Currency,
            order.Subtotal,
            order.Discount,
            order.Shipping,
            order.Tax,
            order.Total,
            responseLines.Count,
            responseLines,
            warnings);
    }

    private static void ValidateRequest(CreateOrderRequest request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (request.Customer is null)
        {
            errors["customer"] = ["Customer is required."];
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Customer.Name))
                errors["customer.name"] = ["Customer name is required."];
            if (string.IsNullOrWhiteSpace(request.Customer.Email) || !request.Customer.Email.Contains('@'))
                errors["customer.email"] = ["A valid customer email is required."];
            if ((request.Customer.Name?.Length ?? 0) > 120)
                errors["customer.name"] = ["Customer name cannot exceed 120 characters."];
            if ((request.Customer.Email?.Length ?? 0) > 250)
                errors["customer.email"] = ["Customer email cannot exceed 250 characters."];
        }

        if (string.IsNullOrWhiteSpace(request.ExternalReference))
            errors["externalReference"] = ["External reference is required."];
        if (request.Lines is null || request.Lines.Count == 0)
            errors["lines"] = ["At least one order line is required."];
        else
        {
            if (request.Lines.Count > 100)
                errors["lines"] = ["An order cannot contain more than 100 lines."];

            for (var index = 0; index < request.Lines.Count; index++)
            {
                var line = request.Lines[index];
                if (line is null)
                {
                    errors[$"lines[{index}]"] = ["Order line cannot be null."];
                    continue;
                }

                if (line.ProductId < 1)
                    errors[$"lines[{index}].productId"] = ["Product ID must be greater than zero."];
                if (line.Quantity < 1 || line.Quantity > 999)
                    errors[$"lines[{index}].quantity"] = ["Quantity must be between 1 and 999."];
            }
        }

        if (request.Priority is < 0 or > 5)
            errors["priority"] = ["Priority must be between 0 and 5."];
        if (request.Currency is not null && request.Currency.Trim().Length != 3)
            errors["currency"] = ["Currency must contain exactly three characters."];

        if (errors.Count > 0)
            throw new OrderValidationException(errors);
    }
}
