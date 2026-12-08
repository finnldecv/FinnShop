using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Catalog;
using Shop.Application.Orders;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController(
    IOrderService orders,
    IValidator<CreateOrderRequest> createValidator,
    IValidator<OrderListQuery> queryValidator) : ControllerBase
{
    public const string IdempotencyKeyHeader = "Idempotency-Key";

    /// <summary>Creates an order from the caller's cart. Send an <c>Idempotency-Key</c> header; a repeat returns the same order with 200.</summary>
    [HttpPost]
    [ProducesResponseType<OrderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status402PaymentRequired)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var key = Request.Headers[IdempotencyKeyHeader].ToString().Trim();
        if (key.Length == 0)
        {
            return this.ValidationFailed(IdempotencyKeyHeader, "The Idempotency-Key header is required.");
        }

        if (key.Length > OrderLimits.MaxIdempotencyKeyLength)
        {
            return this.ValidationFailed(
                IdempotencyKeyHeader, $"The Idempotency-Key header must be at most {OrderLimits.MaxIdempotencyKeyLength} characters.");
        }

        var validation = await createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return this.ValidationFailed(validation);
        }

        var result = await orders.CreateAsync(CurrentUserId(), request, key, cancellationToken);
        if (!result.Succeeded)
        {
            return OrderProblems.Failure(result);
        }

        return result.Replayed
            ? Ok(result.Value)
            : Created($"/api/orders/{result.Value!.Id}", result.Value);
    }

    [HttpGet]
    [ProducesResponseType<PagedResult<OrderDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<OrderDto>>> List(
        [FromQuery] OrderListQuery query, CancellationToken cancellationToken)
    {
        var validation = await queryValidator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return this.ValidationFailed(validation);
        }

        return await orders.ListAsync(CurrentUserId(), query, cancellationToken);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var order = await orders.GetAsync(CurrentUserId(), id, cancellationToken);
        return order is null ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Order not found.") : order;
    }

    private Guid CurrentUserId() => Guid.Parse(User.FindFirstValue("sub")!);
}
