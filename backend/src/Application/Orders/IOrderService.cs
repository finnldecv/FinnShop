using Shop.Application.Catalog;
using Shop.Domain.Enums;

namespace Shop.Application.Orders;

public interface IOrderService
{
    /// <summary>
    /// Creates the order from the user's cart in one transaction. The same key from the same user
    /// returns the original order (<see cref="OrderResult{T}.Replayed"/>) without a second charge.
    /// </summary>
    Task<OrderResult<OrderDto>> CreateAsync(
        Guid userId, CreateOrderRequest request, string idempotencyKey, CancellationToken cancellationToken);

    Task<PagedResult<OrderDto>> ListAsync(Guid userId, OrderListQuery query, CancellationToken cancellationToken);

    /// <summary>Null when the order does not exist or belongs to someone else.</summary>
    Task<OrderDto?> GetAsync(Guid userId, Guid orderId, CancellationToken cancellationToken);

    Task<PagedResult<AdminOrderDto>> ListAllAsync(AdminOrderListQuery query, CancellationToken cancellationToken);

    Task<AdminOrderDto?> GetForAdminAsync(Guid orderId, CancellationToken cancellationToken);

    /// <summary>Applies an allowed transition; cancelling puts the stock back.</summary>
    Task<OrderResult<AdminOrderDto>> UpdateStatusAsync(Guid orderId, OrderStatus status, CancellationToken cancellationToken);
}
