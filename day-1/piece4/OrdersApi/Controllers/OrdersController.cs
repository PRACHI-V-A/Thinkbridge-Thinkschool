using Microsoft.AspNetCore.Mvc;
using OrdersApi.DTOs;
using OrdersApi.Exceptions;
using OrdersApi.Services;

namespace OrdersApi.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(
    IOrderService orderService,
    ILogger<OrdersController> logger) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Create(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await orderService.CreateAsync(
                request,
                HttpContext.Connection.RemoteIpAddress?.ToString(),
                cancellationToken);

            Response.Headers["X-Order-Number"] = result.OrderNumber;
            Response.Headers["X-Order-Status"] = result.Status;
            return Created($"/api/orders/{result.Id}", result);
        }
        catch (OrderValidationException exception)
        {
            logger.LogWarning(exception, "Order request failed validation");
            return BadRequest(new ValidationProblemDetails(exception.Errors)
{
    Status = StatusCodes.Status400BadRequest,
    Title = "Order validation failed"
});
        }
        catch (ProductNotFoundException exception)
        {
            logger.LogWarning(exception, "Order references an unknown product");
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Unknown product",
                Detail = exception.Message
            });
        }
        catch (DuplicateOrderException exception)
        {
            logger.LogWarning(exception, "Duplicate order request");
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Duplicate order",
                Detail = exception.Message
            });
        }
    }
}
