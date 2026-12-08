using OrdersApi.DTOs;

namespace OrdersApi.Services;

public interface IOrderService
{
    Task<OrderResponse> CreateAsync(
        CreateOrderRequest request,
        string? clientIpAddress,
        CancellationToken cancellationToken);
}
