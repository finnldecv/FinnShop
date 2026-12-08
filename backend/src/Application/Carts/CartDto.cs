namespace Shop.Application.Carts;

public record CartItemDto(
    Guid ProductId,
    string Slug,
    string Name,
    string? ImagePath,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    int AvailableStock,
    bool IsAvailable);

public record CartDto(IReadOnlyList<CartItemDto> Items, decimal Subtotal, int ItemCount);
