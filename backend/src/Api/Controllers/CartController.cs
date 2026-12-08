using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Carts;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize]
public class CartController(
    ICartService cart,
    IValidator<CartLineRequest> lineValidator,
    IValidator<SetCartQuantityRequest> quantityValidator,
    IValidator<List<CartLineRequest>> linesValidator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CartDto>> Get(CancellationToken cancellationToken) =>
        await cart.GetAsync(CurrentUserId(), cancellationToken);

    [HttpPost("items")]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CartDto>> AddItem(CartLineRequest request, CancellationToken cancellationToken)
    {
        var validation = await lineValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return this.ValidationFailed(validation);
        }

        return ToActionResult(await cart.AddItemAsync(CurrentUserId(), request, cancellationToken));
    }

    [HttpPut("items/{productId:guid}")]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CartDto>> SetQuantity(
        Guid productId, SetCartQuantityRequest request, CancellationToken cancellationToken)
    {
        var validation = await quantityValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return this.ValidationFailed(validation);
        }

        return ToActionResult(await cart.SetQuantityAsync(CurrentUserId(), productId, request.Quantity, cancellationToken));
    }

    [HttpDelete("items/{productId:guid}")]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CartDto>> RemoveItem(Guid productId, CancellationToken cancellationToken) =>
        ToActionResult(await cart.RemoveItemAsync(CurrentUserId(), productId, cancellationToken));

    [HttpDelete]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CartDto>> Clear(CancellationToken cancellationToken) =>
        await cart.ClearAsync(CurrentUserId(), cancellationToken);

    [HttpPost("merge")]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CartDto>> Merge(List<CartLineRequest> lines, CancellationToken cancellationToken)
    {
        var validation = await linesValidator.ValidateAsync(lines, cancellationToken);
        if (!validation.IsValid)
        {
            return this.ValidationFailed(validation);
        }

        return await cart.MergeAsync(CurrentUserId(), lines, cancellationToken);
    }

    [HttpPost("preview")]
    [AllowAnonymous]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CartDto>> Preview(List<CartLineRequest> lines, CancellationToken cancellationToken)
    {
        var validation = await linesValidator.ValidateAsync(lines, cancellationToken);
        if (!validation.IsValid)
        {
            return this.ValidationFailed(validation);
        }

        return ToActionResult(await cart.PreviewAsync(lines, cancellationToken));
    }

    private Guid CurrentUserId() => Guid.Parse(User.FindFirstValue("sub")!);

    private ActionResult<CartDto> ToActionResult(CartResult result) => result.Status switch
    {
        CartStatus.Success => result.Cart!,
        CartStatus.NotFound => Problem(statusCode: StatusCodes.Status404NotFound, title: result.Message),
        CartStatus.InvalidProduct => this.ValidationFailed("productId", result.Message!),
        CartStatus.InsufficientStock => this.ValidationFailed("quantity", result.Message!),
        _ => Problem(statusCode: StatusCodes.Status500InternalServerError),
    };
}
