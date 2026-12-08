using Microsoft.EntityFrameworkCore;
using Shop.Application.Carts;
using Shop.Domain.Entities;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Carts;

public class CartService(AppDbContext db, TimeProvider clock) : ICartService
{
    public async Task<CartDto> GetAsync(Guid userId, CancellationToken cancellationToken) =>
        CartMapper.ToDto(ToLines(await GetOrCreateCartAsync(userId, cancellationToken)));

    public async Task<CartResult> AddItemAsync(Guid userId, CartLineRequest line, CancellationToken cancellationToken)
    {
        var product = await FindActiveProductAsync(line.ProductId, cancellationToken);
        if (product is null)
        {
            return new CartResult(CartStatus.InvalidProduct, Message: "Product not found.");
        }

        var cart = await GetOrCreateCartAsync(userId, cancellationToken);
        var item = cart.Items.FirstOrDefault(i => i.ProductId == product.Id);
        var total = (item?.Quantity ?? 0) + line.Quantity;
        if (total > CartMapper.StockLimit(product))
        {
            return OverStock(product);
        }

        if (item is null)
        {
            cart.Items.Add(new CartItem { CartId = cart.Id, ProductId = product.Id, Product = product, Quantity = total });
        }
        else
        {
            item.Quantity = total;
        }

        return await SaveAsync(cart, cancellationToken);
    }

    public async Task<CartResult> SetQuantityAsync(Guid userId, Guid productId, int quantity, CancellationToken cancellationToken)
    {
        var cart = await GetOrCreateCartAsync(userId, cancellationToken);
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        if (item is null)
        {
            return new CartResult(CartStatus.NotFound, Message: "Item is not in the cart.");
        }

        var product = item.Product!;
        if (!product.IsActive)
        {
            return new CartResult(CartStatus.InvalidProduct, Message: "This product is no longer available.");
        }

        if (quantity > CartMapper.StockLimit(product))
        {
            return OverStock(product);
        }

        item.Quantity = quantity;
        return await SaveAsync(cart, cancellationToken);
    }

    public async Task<CartResult> RemoveItemAsync(Guid userId, Guid productId, CancellationToken cancellationToken)
    {
        var cart = await GetOrCreateCartAsync(userId, cancellationToken);
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        if (item is null)
        {
            return new CartResult(CartStatus.NotFound, Message: "Item is not in the cart.");
        }

        cart.Items.Remove(item);
        db.CartItems.Remove(item);
        return await SaveAsync(cart, cancellationToken);
    }

    public async Task<CartDto> ClearAsync(Guid userId, CancellationToken cancellationToken)
    {
        var cart = await GetOrCreateCartAsync(userId, cancellationToken);
        db.CartItems.RemoveRange(cart.Items);
        cart.Items.Clear();
        cart.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return CartMapper.ToDto([]);
    }

    public async Task<CartDto> MergeAsync(Guid userId, IReadOnlyList<CartLineRequest> lines, CancellationToken cancellationToken)
    {
        var cart = await GetOrCreateCartAsync(userId, cancellationToken);
        var wanted = Combine(lines);
        var ids = wanted.Keys.ToList();
        var products = await db.Products.Where(p => p.IsActive && ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, cancellationToken);

        foreach (var (productId, quantity) in wanted)
        {
            if (!products.TryGetValue(productId, out var product))
            {
                continue;
            }

            var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
            var total = Math.Min((item?.Quantity ?? 0) + quantity, CartMapper.StockLimit(product));
            if (total <= 0)
            {
                continue;
            }

            if (item is null)
            {
                cart.Items.Add(new CartItem { CartId = cart.Id, ProductId = productId, Product = product, Quantity = total });
            }
            else
            {
                item.Quantity = Math.Max(item.Quantity, total);
            }
        }

        cart.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return CartMapper.ToDto(ToLines(cart));
    }

    public async Task<CartResult> PreviewAsync(IReadOnlyList<CartLineRequest> lines, CancellationToken cancellationToken)
    {
        var wanted = Combine(lines);
        var ids = wanted.Keys.ToList();
        var products = await db.Products.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, cancellationToken);
        if (ids.Any(id => !products.ContainsKey(id)))
        {
            return new CartResult(CartStatus.InvalidProduct, Message: "One or more products do not exist.");
        }

        return new CartResult(CartStatus.Success, CartMapper.ToDto(wanted.Select(w => (products[w.Key], w.Value))));
    }

    /// <summary>Sums repeated products, keeps first-seen order, and caps each line at the maximum quantity.</summary>
    private static Dictionary<Guid, int> Combine(IEnumerable<CartLineRequest> lines)
    {
        var combined = new Dictionary<Guid, int>();
        foreach (var line in lines)
        {
            combined[line.ProductId] = Math.Min(combined.GetValueOrDefault(line.ProductId) + line.Quantity, CartLimits.MaxQuantity);
        }

        return combined;
    }

    private static IEnumerable<(Product Product, int Quantity)> ToLines(Cart cart) =>
        cart.Items.OrderBy(i => i.Id).Select(i => (i.Product!, i.Quantity));

    private static CartResult OverStock(Product product) => new(
        CartStatus.InsufficientStock,
        Message: product.StockQuantity <= 0
            ? "This product is out of stock."
            : $"Only {CartMapper.StockLimit(product)} available.");

    private Task<Product?> FindActiveProductAsync(Guid id, CancellationToken cancellationToken) =>
        db.Products.FirstOrDefaultAsync(p => p.Id == id && p.IsActive, cancellationToken);

    private async Task<Cart> GetOrCreateCartAsync(Guid userId, CancellationToken cancellationToken)
    {
        var cart = await db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
        if (cart is not null)
        {
            return cart;
        }

        cart = new Cart { UserId = userId, UpdatedAt = clock.GetUtcNow() };
        db.Carts.Add(cart);
        await db.SaveChangesAsync(cancellationToken);
        return cart;
    }

    private async Task<CartResult> SaveAsync(Cart cart, CancellationToken cancellationToken)
    {
        cart.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return new CartResult(CartStatus.Success, CartMapper.ToDto(ToLines(cart)));
    }
}
