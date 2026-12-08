using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Catalog;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/admin/products")]
[Authorize(Policy = "AdminOnly")]
public class AdminProductsController(
    IProductAdminService products,
    IValidator<ProductQuery> queryValidator,
    IValidator<CreateProductRequest> createValidator,
    IValidator<UpdateProductRequest> updateValidator) : ControllerBase
{
    // Slightly above the 2 MB image limit to allow for multipart overhead; the service enforces the exact limit.
    private const int MaxUploadRequestBytes = 3 * 1024 * 1024;

    [HttpGet]
    [ProducesResponseType<PagedResult<ProductDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ProductDto>>> List(
        [FromQuery] ProductQuery query, CancellationToken cancellationToken)
    {
        var validation = await queryValidator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return this.ValidationFailed(validation);
        }

        return await products.ListAsync(query, cancellationToken);
    }

    [HttpPost]
    [ProducesResponseType<ProductDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductDto>> Create(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var validation = await createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return this.ValidationFailed(validation);
        }

        var result = await products.CreateAsync(request, cancellationToken);
        return result.Succeeded
            ? Created($"/api/products/{result.Value!.Slug}", result.Value)
            : ToFailure(result);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> Update(
        Guid id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        var validation = await updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return this.ValidationFailed(validation);
        }

        var result = await products.UpdateAsync(id, request, cancellationToken);
        return result.Succeeded ? result.Value! : ToFailure(result);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await products.DeactivateAsync(id, cancellationToken);
        return result.Succeeded ? NoContent() : ToFailure(result);
    }

    [HttpPost("{id:guid}/image")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadRequestBytes)]
    [ProducesResponseType<ProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> UploadImage(
        Guid id, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return this.ValidationFailed("file", "An image file is required.");
        }

        if (file.Length > ImageFormat.MaxBytes)
        {
            return this.ValidationFailed("file", "Image must be 2 MB or smaller.");
        }

        await using var stream = file.OpenReadStream();
        var result = await products.SetImageAsync(id, new ProductImageUpload(stream, file.ContentType), cancellationToken);
        return result.Succeeded ? result.Value! : ToFailure(result);
    }

    private ActionResult ToFailure<T>(CatalogResult<T> result) => result.Status switch
    {
        CatalogStatus.NotFound => Problem(statusCode: StatusCodes.Status404NotFound, title: result.Message),
        CatalogStatus.InvalidCategory => this.ValidationFailed("categoryId", result.Message!),
        CatalogStatus.InvalidImage => this.ValidationFailed("file", result.Message!),
        _ => Problem(statusCode: StatusCodes.Status500InternalServerError),
    };
}
