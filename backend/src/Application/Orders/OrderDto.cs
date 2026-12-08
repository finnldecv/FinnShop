namespace Shop.Application.Orders;

public record ShippingAddressDto(
    string FullName,
    string Line1,
    string? Line2,
    string City,
    string PostalCode,
    string Country);

public record OrderItemDto(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity, decimal LineTotal);

/// <param name="Status">Pending, Paid, Shipped, Delivered, or Cancelled.</param>
public record OrderDto(
    Guid Id,
    string Status,
    decimal Subtotal,
    decimal Total,
    ShippingAddressDto ShippingAddress,
    IReadOnlyList<OrderItemDto> Items,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public record OrderCustomerDto(Guid Id, string? Email, string? FullName);

public record AdminOrderDto(
    Guid Id,
    string Status,
    decimal Subtotal,
    decimal Total,
    ShippingAddressDto ShippingAddress,
    IReadOnlyList<OrderItemDto> Items,
    OrderCustomerDto Customer,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
