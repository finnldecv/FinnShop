using Shop.Application.Carts;
using Shop.Domain.Entities;

namespace Shop.Infrastructure.Carts;

internal static class CartMapper
{
    /// <summary>
    /// Prices lines from the current products. A line is available when its product is active and in stock;
    /// the shown quantity is capped at stock, and unavailable lines are left out of the totals.
    /// </summary>
    public static CartDto ToDto(IEnumerable<(Product Product, int Quantity)> lines)
    {
        var items = lines.Select(l =>
        {
            var p = l.Product;
            var available = p.IsActive && p.StockQuantity > 0;
            var quantity = available ? Math.Min(l.Quantity, p.StockQuantity) : l.Quantity;
            return new CartItemDto(
                p.Id, p.Slug, p.Name, p.ImagePath, p.Price, quantity, p.Price * quantity,
                Math.Max(p.StockQuantity, 0), available);
        }).ToList();

        var counted = items.Where(i => i.IsAvailable).ToList();
        return new CartDto(items, counted.Sum(i => i.LineTotal), counted.Sum(i => i.Quantity));
    }

    public static int StockLimit(Product product) => Math.Min(CartLimits.MaxQuantity, Math.Max(product.StockQuantity, 0));
}
