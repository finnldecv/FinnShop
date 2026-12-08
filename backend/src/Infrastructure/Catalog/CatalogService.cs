using Microsoft.EntityFrameworkCore;
using Shop.Application.Catalog;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Catalog;

public class CatalogService(AppDbContext db) : ICatalogService
{
    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        await db.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug))
            .ToListAsync(cancellationToken);

    public Task<PagedResult<ProductDto>> GetProductsAsync(ProductQuery query, CancellationToken cancellationToken) =>
        db.Products.AsNoTracking().Where(p => p.IsActive).ToPageAsync(query, cancellationToken);

    public Task<ProductDto?> GetProductBySlugAsync(string slug, CancellationToken cancellationToken) =>
        db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Slug == slug)
            .SelectDto()
            .FirstOrDefaultAsync(cancellationToken);
}
