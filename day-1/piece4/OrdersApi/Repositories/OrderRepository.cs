using Microsoft.EntityFrameworkCore;
using OrdersApi.Data;
using OrdersApi.Models;

namespace OrdersApi.Repositories;

public sealed class OrderRepository(OrdersDbContext db) : IOrderRepository
{
    public Task<bool> ExternalReferenceExistsAsync(
        string externalReference,
        CancellationToken cancellationToken) =>
        db.Orders.AnyAsync(x => x.ExternalReference == externalReference, cancellationToken);

    public Task<Customer?> GetCustomerByEmailAsync(
        string email,
        CancellationToken cancellationToken) =>
        db.Customers.FirstOrDefaultAsync(x => x.Email == email, cancellationToken);

    // DbSet.Add only updates EF's change tracker; it performs no database I/O.
    public void AddCustomer(Customer customer) => db.Customers.Add(customer);

    public async Task<IReadOnlyDictionary<int, Product>> GetProductsByIdsAsync(
        IEnumerable<int> productIds,
        CancellationToken cancellationToken)
    {
        var ids = productIds.Distinct().ToArray();
        return await db.Products
            .Where(product => ids.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, cancellationToken);
    }

    public Task<Coupon?> GetEnabledCouponAsync(
        string code,
        CancellationToken cancellationToken) =>
        db.Coupons.FirstOrDefaultAsync(
            coupon => coupon.Code == code && coupon.IsEnabled,
            cancellationToken);

    public async Task SaveOrderAndAuditAsync(
        Order order,
        OrderAudit audit,
        CancellationToken cancellationToken)
    {
        // Customer changes, order, lines, coupon usage and audit are committed atomically.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Orders.Add(order);
        audit.Order = order;
        db.OrderAudits.Add(audit);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
