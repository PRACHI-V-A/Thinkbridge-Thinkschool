namespace OrdersApi.Exceptions;

public sealed class ProductNotFoundException(int productId)
    : Exception($"Product {productId} was not found.") { }
