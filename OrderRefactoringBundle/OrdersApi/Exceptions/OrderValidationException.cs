namespace OrdersApi.Exceptions;

public sealed class OrderValidationException(
    Dictionary<string, string[]> errors)
    : Exception("The order request is invalid.")
{
    public Dictionary<string, string[]> Errors { get; } = errors;
}
