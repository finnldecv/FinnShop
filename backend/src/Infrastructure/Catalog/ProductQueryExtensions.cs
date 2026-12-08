using Microsoft.EntityFrameworkCore;
using Shop.Application.Catalog;
using Shop.Domain.Entities;
using Shop.Infrastructure.Persistence;
using Shop.Infrastructure.Storage;

namespace Shop.Infrastructure.Catalog;

internal static class ProductQueryExtensions
{
    public static IQueryable<Product> Filter(this IQueryable<Product> products, ProductQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{EscapeLike(query.Search.Trim())}%";
            products = products.Where(p =>
                EF.Functions.ILike(p.Name, pattern, "\\") || EF.Functions.ILike(p.Description, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var slug = query.Category.Trim().ToLowerInvariant();
            products = products.Where(p => p.Category!.Slug == slug);
        }

        if (query.MinPrice is { } min)
        {
            products = products.Where(p => p.Price >= min);
        }

        if (query.MaxPrice is { } max)
        {
            products = products.Where(p => p.Price <= max);
        }

        return products;
    }

    // Id is the tie-breaker so paging is stable.
    public static IQueryable<Product> Sort(this IQueryable<Product> products, ProductSort sort) => sort switch
    {
        ProductSort.PriceAsc => products.OrderBy(p => p.Price).ThenBy(p => p.Id),
        ProductSort.PriceDesc => products.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
        ProductSort.Name => products.OrderBy(p => p.Name).ThenBy(p => p.Id),
        _ => products.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id),
    };

    public static async Task<PagedResult<ProductDto>> ToPageAsync(
        this IQueryable<Product> products, ProductQuery query, CancellationToken cancellationToken)
    {
        var filtered = products.Filter(query);
        var pageSize = query.EffectivePageSize;

        var total = await filtered.CountAsync(cancellationToken);
        var items = await filtered
            .Sort(query.Sort)
            .Skip((query.Page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToDto)
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductDto>(items, query.Page, pageSize, total);
    }

    public static IQueryable<ProductDto> SelectDto(this IQueryable<Product> products) => products.Select(ToDto);

    private static readonly System.Linq.Expressions.Expression<Func<Product, ProductDto>> ToDto = p => new ProductDto(
        p.Id,
        p.Name,
        p.Slug,
        p.Description,
        p.Price,
        p.StockQuantity,
        p.ImagePath == null ? null : FileStorageOptions.RequestPath + "/" + p.ImagePath,
        p.IsActive,
        p.CategoryId,
        p.Category!.Name,
        p.Category.Slug,
        p.CreatedAt);

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
