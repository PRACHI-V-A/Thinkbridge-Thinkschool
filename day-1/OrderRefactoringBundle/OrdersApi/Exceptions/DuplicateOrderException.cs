namespace OrdersApi.Exceptions;

public sealed class DuplicateOrderException(string externalReference)
    : Exception($"An order with external reference '{externalReference}' already exists.") { }
