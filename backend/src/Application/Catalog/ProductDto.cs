namespace Shop.Application.Catalog;

public record ProductDto(
    Guid Id,
    string Name,
    string Slug,
    string Description,
    decimal Price,
    int StockQuantity,
    string? ImageUrl,
    bool IsActive,
    Guid CategoryId,
    string CategoryName,
    string CategorySlug,
    DateTimeOffset CreatedAt);
