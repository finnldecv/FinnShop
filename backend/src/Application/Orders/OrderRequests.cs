using System.Text.Json.Serialization;
using Shop.Domain.Enums;

namespace Shop.Application.Orders;

public record ShippingAddressRequest(
    string FullName,
    string Line1,
    string? Line2,
    string City,
    string PostalCode,
    string Country);

/// <summary>The order is built from the server cart; the client sends no items or prices.</summary>
public record CreateOrderRequest(ShippingAddressRequest ShippingAddress, string PaymentToken);

/// <param name="Status">The status name, for example <c>Shipped</c>.</param>
public record UpdateOrderStatusRequest([property: JsonConverter(typeof(JsonStringEnumConverter))] OrderStatus Status);

public class OrderListQuery
{
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 50;

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;

    public int EffectivePageSize => Math.Min(PageSize, MaxPageSize);
}

public class AdminOrderListQuery : OrderListQuery
{
    public OrderStatus? Status { get; init; }
}
