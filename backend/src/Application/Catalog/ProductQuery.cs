namespace Shop.Application.Catalog;

public class ProductQuery
{
    public const int DefaultPageSize = 12;
    public const int MaxPageSize = 50;

    public string? Search { get; init; }
    public string? Category { get; init; }
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public ProductSort Sort { get; init; } = ProductSort.Newest;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;

    /// <summary>Page size after applying the cap.</summary>
    public int EffectivePageSize => Math.Min(PageSize, MaxPageSize);
}
