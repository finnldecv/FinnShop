using Shop.Application.Orders;
using Shop.Domain.Entities;

namespace Shop.Infrastructure.Orders;

internal static class OrderMapper
{
    public static OrderDto ToDto(Order o) => new(
        o.Id, o.Status.ToString(), o.Subtotal, o.Total, ToAddress(o), ToItems(o), o.CreatedAt, o.UpdatedAt);

    public static AdminOrderDto ToAdminDto(Order o, OrderCustomerDto customer) => new(
        o.Id, o.Status.ToString(), o.Subtotal, o.Total, ToAddress(o), ToItems(o), customer, o.CreatedAt, o.UpdatedAt);

    private static ShippingAddressDto ToAddress(Order o) => new(
        o.ShippingFullName, o.ShippingLine1, o.ShippingLine2, o.ShippingCity, o.ShippingPostalCode, o.ShippingCountry);

    // Ids are time-ordered, so this keeps the order the lines were created in.
    private static List<OrderItemDto> ToItems(Order o) => o.Items
        .OrderBy(i => i.Id)
        .Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.UnitPrice, i.Quantity, i.LineTotal))
        .ToList();
}
