namespace Shop.Application.Carts;

public enum CartStatus
{
    Success,
    /// <summary>The line is not in the cart.</summary>
    NotFound,
    /// <summary>A product id does not exist or the product is inactive.</summary>
    InvalidProduct,
    /// <summary>The requested quantity is above the current stock.</summary>
    InsufficientStock,
}

public record CartResult(CartStatus Status, CartDto? Cart = null, string? Message = null)
{
    public bool Succeeded => Status == CartStatus.Success;
}
