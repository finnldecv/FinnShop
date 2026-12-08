namespace Shop.Application.Catalog;

/// <summary>Public, read-only catalog. Only active products are visible.</summary>
public interface ICatalogService
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken);

    Task<PagedResult<ProductDto>> GetProductsAsync(ProductQuery query, CancellationToken cancellationToken);

    Task<ProductDto?> GetProductBySlugAsync(string slug, CancellationToken cancellationToken);
}
