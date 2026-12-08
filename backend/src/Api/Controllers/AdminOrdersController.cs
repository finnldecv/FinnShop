using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Catalog;
using Shop.Application.Orders;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/admin/orders")]
[Authorize(Policy = "AdminOnly")]
public class AdminOrdersController(
    IOrderService orders,
    IValidator<AdminOrderListQuery> queryValidator,
    IValidator<UpdateOrderStatusRequest> statusValidator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<AdminOrderDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<AdminOrderDto>>> List(
        [FromQuery] AdminOrderListQuery query, CancellationToken cancellationToken)
    {
        var validation = await queryValidator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return this.ValidationFailed(validation);
        }

        return await orders.ListAllAsync(query, cancellationToken);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<AdminOrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminOrderDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var order = await orders.GetForAdminAsync(id, cancellationToken);
        return order is null ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Order not found.") : order;
    }

    [HttpPut("{id:guid}/status")]
    [ProducesResponseType<AdminOrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AdminOrderDto>> UpdateStatus(
        Guid id, UpdateOrderStatusRequest request, CancellationToken cancellationToken)
    {
        var validation = await statusValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return this.ValidationFailed(validation);
        }

        var result = await orders.UpdateStatusAsync(id, request.Status, cancellationToken);
        return result.Succeeded ? result.Value! : OrderProblems.Failure(result);
    }
}
