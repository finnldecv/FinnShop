namespace Shop.Application.Carts;

public interface ICartService
{
    /// <summary>Returns the user's cart, creating an empty one if none exists.</summary>
    Task<CartDto> GetAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Adds the quantity to the line. Fails when the total would exceed the stock.</summary>
    Task<CartResult> AddItemAsync(Guid userId, CartLineRequest line, CancellationToken cancellationToken);

    /// <summary>Sets the quantity of an existing line. Fails when it exceeds the stock.</summary>
    Task<CartResult> SetQuantityAsync(Guid userId, Guid productId, int quantity, CancellationToken cancellationToken);

    Task<CartResult> RemoveItemAsync(Guid userId, Guid productId, CancellationToken cancellationToken);

    Task<CartDto> ClearAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Adds guest lines to the cart, capping at stock; unknown or inactive products are skipped.</summary>
    Task<CartDto> MergeAsync(Guid userId, IReadOnlyList<CartLineRequest> lines, CancellationToken cancellationToken);

    /// <summary>Prices the lines without saving anything. Fails when a product id does not exist.</summary>
    Task<CartResult> PreviewAsync(IReadOnlyList<CartLineRequest> lines, CancellationToken cancellationToken);
}
