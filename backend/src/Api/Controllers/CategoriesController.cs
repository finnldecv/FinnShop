using Microsoft.AspNetCore.Mvc;
using Shop.Application.Catalog;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController(ICatalogService catalog) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CategoryDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<CategoryDto>> GetAll(CancellationToken cancellationToken) =>
        await catalog.GetCategoriesAsync(cancellationToken);
}
