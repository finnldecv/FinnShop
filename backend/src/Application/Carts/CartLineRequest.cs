namespace Shop.Application.Carts;

/// <summary>A product and a quantity. Never carries a price: prices always come from the product.</summary>
public record CartLineRequest(Guid ProductId, int Quantity);

public record SetCartQuantityRequest(int Quantity);
