namespace Shop.Application.Catalog;

public interface IProductAdminService
{
    /// <summary>Lists products including inactive ones.</summary>
    Task<PagedResult<ProductDto>> ListAsync(ProductQuery query, CancellationToken cancellationToken);

    Task<CatalogResult<ProductDto>> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken);

    Task<CatalogResult<ProductDto>> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken);

    /// <summary>Soft delete: sets <c>IsActive</c> to false because order items reference products.</summary>
    Task<CatalogResult<ProductDto>> DeactivateAsync(Guid id, CancellationToken cancellationToken);

    Task<CatalogResult<ProductDto>> SetImageAsync(Guid id, ProductImageUpload image, CancellationToken cancellationToken);
}
