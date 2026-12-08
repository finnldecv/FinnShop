namespace Shop.Application.Catalog;

public enum CatalogStatus
{
    Success,
    NotFound,
    InvalidCategory,
    InvalidImage,
}

public record CatalogResult<T>(CatalogStatus Status, T? Value = default, string? Message = null)
{
    public bool Succeeded => Status == CatalogStatus.Success;
}
