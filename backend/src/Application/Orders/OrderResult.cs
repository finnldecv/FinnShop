namespace Shop.Application.Orders;

public enum OrderError
{
    None,
    /// <summary>The cart has no lines.</summary>
    EmptyCart,
    /// <summary>A cart line points at a product that is no longer sold.</summary>
    ItemsUnavailable,
    /// <summary>A cart line asks for more than the stock holds.</summary>
    InsufficientStock,
    PaymentFailed,
    NotFound,
    InvalidTransition,
}

public record StockShortage(Guid ProductId, string ProductName, int Requested, int Available);

public record OrderResult<T>(
    OrderError Error,
    T? Value = default,
    string? Message = null,
    IReadOnlyList<StockShortage>? Shortages = null,
    bool Replayed = false)
{
    public bool Succeeded => Error == OrderError.None;
}
