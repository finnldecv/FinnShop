namespace Shop.Application.Catalog;

public record CreateProductRequest(
    string Name,
    string Description,
    decimal Price,
    int StockQuantity,
    Guid CategoryId);

/// <param name="RegenerateSlug">Only takes effect when the name changed.</param>
/// <param name="IsActive">Null keeps the current value; true reactivates a soft-deleted product.</param>
public record UpdateProductRequest(
    string Name,
    string Description,
    decimal Price,
    int StockQuantity,
    Guid CategoryId,
    bool RegenerateSlug = false,
    bool? IsActive = null);
