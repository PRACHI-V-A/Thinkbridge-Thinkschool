using OrdersApi.Models;

namespace OrdersApi.Repositories;

public interface IOrderRepository
{
    Task<bool> ExternalReferenceExistsAsync(string externalReference, CancellationToken cancellationToken);
    Task<Customer?> GetCustomerByEmailAsync(string email, CancellationToken cancellationToken);
    void AddCustomer(Customer customer);
    Task<IReadOnlyDictionary<int, Product>> GetProductsByIdsAsync(
        IEnumerable<int> productIds,
        CancellationToken cancellationToken);
    Task<Coupon?> GetEnabledCouponAsync(string code, CancellationToken cancellationToken);
    Task SaveOrderAndAuditAsync(Order order, OrderAudit audit, CancellationToken cancellationToken);
}
