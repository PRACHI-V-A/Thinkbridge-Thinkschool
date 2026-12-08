namespace OrdersApi.DTOs;

public sealed record OrderResponse(
    int Id,
    string OrderNumber,
    string Status,
    string Currency,
    decimal Subtotal,
    decimal Discount,
    decimal Shipping,
    decimal Tax,
    decimal GrandTotal,
    int LineCount,
    IReadOnlyList<OrderLineResponse> Lines,
    IReadOnlyList<string> Warnings);

public sealed record OrderLineResponse(
    int ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);
