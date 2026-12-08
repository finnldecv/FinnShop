using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shop.Application.Catalog;
using Shop.Application.Orders;
using Shop.Domain.Entities;
using Shop.Domain.Enums;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Orders;

public class OrderService(AppDbContext db, IPaymentGateway payments, TimeProvider clock) : IOrderService
{
    public async Task<OrderResult<OrderDto>> CreateAsync(
        Guid userId, CreateOrderRequest request, string idempotencyKey, CancellationToken cancellationToken)
    {
        var replay = await FindByKeyAsync(userId, idempotencyKey, cancellationToken);
        if (replay is not null)
        {
            return Replay(replay);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var cart = await db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
        if (cart is null || cart.Items.Count == 0)
        {
            return new OrderResult<OrderDto>(OrderError.EmptyCart, Message: "Your cart is empty.");
        }

        // Lock rows in a fixed order so two checkouts of overlapping carts cannot deadlock.
        var lines = cart.Items.OrderBy(i => i.ProductId).ToList();

        var unavailable = lines.Where(l => !l.Product!.IsActive).Select(l => l.Product!.Name).ToList();
        if (unavailable.Count > 0)
        {
            return new OrderResult<OrderDto>(
                OrderError.ItemsUnavailable,
                Message: $"No longer available: {string.Join(", ", unavailable)}.");
        }

        var shortages = lines
            .Where(l => l.Product!.StockQuantity < l.Quantity)
            .Select(l => new StockShortage(l.ProductId, l.Product!.Name, l.Quantity, Math.Max(l.Product.StockQuantity, 0)))
            .ToList();
        if (shortages.Count > 0)
        {
            return InsufficientStock(shortages);
        }

        // The conditional update is the real guard: it only succeeds while the stock still covers the quantity,
        // and it holds the row lock until the transaction ends.
        var now = clock.GetUtcNow();
        foreach (var line in lines)
        {
            var productId = line.ProductId;
            var quantity = line.Quantity;
            var updated = await db.Products
                .Where(p => p.Id == productId && p.IsActive && p.StockQuantity >= quantity)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity - quantity)
                          .SetProperty(p => p.UpdatedAt, now),
                    cancellationToken);
            if (updated == 0)
            {
                var current = await db.Products.AsNoTracking()
                    .Where(p => p.Id == productId)
                    .Select(p => new { p.StockQuantity, p.IsActive })
                    .FirstAsync(cancellationToken);
                return current.IsActive
                    ? InsufficientStock([new StockShortage(productId, line.Product!.Name, quantity, Math.Max(current.StockQuantity, 0))])
                    : new OrderResult<OrderDto>(OrderError.ItemsUnavailable, Message: $"No longer available: {line.Product!.Name}.");
            }
        }

        // Our updates hold the rows, so these prices cannot change before the transaction ends.
        var ids = lines.Select(l => l.ProductId).ToList();
        var prices = await db.Products.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.Name, p.Price })
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var order = new Order
        {
            UserId = userId,
            IdempotencyKey = idempotencyKey,
            ShippingFullName = request.ShippingAddress.FullName.Trim(),
            ShippingLine1 = request.ShippingAddress.Line1.Trim(),
            ShippingLine2 = string.IsNullOrWhiteSpace(request.ShippingAddress.Line2) ? null : request.ShippingAddress.Line2.Trim(),
            ShippingCity = request.ShippingAddress.City.Trim(),
            ShippingPostalCode = request.ShippingAddress.PostalCode.Trim(),
            ShippingCountry = request.ShippingAddress.Country.Trim().ToUpperInvariant(),
            CreatedAt = now,
            UpdatedAt = now,
        };
        foreach (var line in lines)
        {
            var product = prices[line.ProductId];
            order.Items.Add(new OrderItem
            {
                OrderId = order.Id,
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = line.Quantity,
                LineTotal = product.Price * line.Quantity,
            });
        }

        order.Subtotal = order.Items.Sum(i => i.LineTotal);
        order.Total = order.Subtotal;

        try
        {
            db.Orders.Add(order);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A request with the same key committed first; its order is the answer.
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            var winner = await FindByKeyAsync(userId, idempotencyKey, cancellationToken);
            if (winner is null)
            {
                throw;
            }

            return Replay(winner);
        }

        var payment = await payments.ChargeAsync(
            new PaymentRequest(order.Total, request.PaymentToken, idempotencyKey), cancellationToken);
        if (!payment.Succeeded)
        {
            // Rolling back removes the order and puts the stock back.
            await transaction.RollbackAsync(cancellationToken);
            return new OrderResult<OrderDto>(OrderError.PaymentFailed, Message: payment.FailureReason ?? "Payment failed.");
        }

        order.MarkPaid();
        order.UpdatedAt = clock.GetUtcNow();
        db.CartItems.RemoveRange(cart.Items);
        cart.UpdatedAt = order.UpdatedAt;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new OrderResult<OrderDto>(OrderError.None, OrderMapper.ToDto(order));
    }

    public async Task<PagedResult<OrderDto>> ListAsync(Guid userId, OrderListQuery query, CancellationToken cancellationToken)
    {
        var orders = db.Orders.AsNoTracking().Where(o => o.UserId == userId);
        var total = await orders.CountAsync(cancellationToken);
        var page = await orders
            .Include(o => o.Items)
            .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
            .Skip((query.Page - 1) * query.EffectivePageSize)
            .Take(query.EffectivePageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<OrderDto>(page.Select(OrderMapper.ToDto).ToList(), query.Page, query.EffectivePageSize, total);
    }

    public async Task<OrderDto?> GetAsync(Guid userId, Guid orderId, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken);
        return order is null ? null : OrderMapper.ToDto(order);
    }

    public async Task<PagedResult<AdminOrderDto>> ListAllAsync(AdminOrderListQuery query, CancellationToken cancellationToken)
    {
        var orders = db.Orders.AsNoTracking().AsQueryable();
        if (query.Status is { } status)
        {
            orders = orders.Where(o => o.Status == status);
        }

        var total = await orders.CountAsync(cancellationToken);
        var page = await orders
            .Include(o => o.Items)
            .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
            .Skip((query.Page - 1) * query.EffectivePageSize)
            .Take(query.EffectivePageSize)
            .ToListAsync(cancellationToken);

        var customers = await LoadCustomersAsync(page.Select(o => o.UserId).Distinct().ToList(), cancellationToken);
        return new PagedResult<AdminOrderDto>(
            page.Select(o => OrderMapper.ToAdminDto(o, customers[o.UserId])).ToList(),
            query.Page, query.EffectivePageSize, total);
    }

    public async Task<AdminOrderDto?> GetForAdminAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        if (order is null)
        {
            return null;
        }

        var customers = await LoadCustomersAsync([order.UserId], cancellationToken);
        return OrderMapper.ToAdminDto(order, customers[order.UserId]);
    }

    public async Task<OrderResult<AdminOrderDto>> UpdateStatusAsync(
        Guid orderId, OrderStatus status, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        if (order is null)
        {
            return new OrderResult<AdminOrderDto>(OrderError.NotFound, Message: "Order not found.");
        }

        var from = order.Status;
        if (!Order.CanTransition(from, status))
        {
            return Invalid(from, status);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Only one request can move the order away from `from`, so stock is restored at most once.
        var now = clock.GetUtcNow();
        var changed = await db.Orders
            .Where(o => o.Id == orderId && o.Status == from)
            .ExecuteUpdateAsync(
                s => s.SetProperty(o => o.Status, status).SetProperty(o => o.UpdatedAt, now),
                cancellationToken);
        if (changed == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Invalid((await db.Orders.AsNoTracking().Where(o => o.Id == orderId).Select(o => o.Status).FirstAsync(cancellationToken)), status);
        }

        if (status == OrderStatus.Cancelled)
        {
            foreach (var item in order.Items.OrderBy(i => i.ProductId))
            {
                var productId = item.ProductId;
                var quantity = item.Quantity;
                await db.Products
                    .Where(p => p.Id == productId)
                    .ExecuteUpdateAsync(
                        s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity + quantity)
                              .SetProperty(p => p.UpdatedAt, now),
                        cancellationToken);
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return new OrderResult<AdminOrderDto>(OrderError.None, await GetForAdminAsync(orderId, cancellationToken));
    }

    private static OrderResult<AdminOrderDto> Invalid(OrderStatus from, OrderStatus to) =>
        new(OrderError.InvalidTransition, Message: $"An order that is {from} cannot be changed to {to}.");

    private static OrderResult<OrderDto> InsufficientStock(IReadOnlyList<StockShortage> shortages) => new(
        OrderError.InsufficientStock,
        Message: "Some items do not have enough stock.",
        Shortages: shortages);

    private static OrderResult<OrderDto> Replay(Order order) =>
        new(OrderError.None, OrderMapper.ToDto(order), Replayed: true);

    private Task<Order?> FindByKeyAsync(Guid userId, string key, CancellationToken cancellationToken) =>
        db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.UserId == userId && o.IdempotencyKey == key, cancellationToken);

    private async Task<Dictionary<Guid, OrderCustomerDto>> LoadCustomersAsync(
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new OrderCustomerDto(u.Id, u.Email, u.FullName))
            .ToDictionaryAsync(c => c.Id, cancellationToken);
}
