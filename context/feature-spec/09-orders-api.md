# 09 Checkout and Orders API

Read the files in `context/` first, then implement exactly as specified.

## Goal

Create orders from the signed-in user's cart with mock payment,
list the user's orders, and let admins manage order status.

## Scope

Backend only.

## Design decisions

- An order is created from the server cart only; the request
  carries the shipping address and a payment token, never prices or
  items
- Order creation is one database transaction: validate stock,
  decrement stock, insert order and items (with name and price
  snapshots), charge the payment, clear the cart. Any failure rolls
  everything back
- Stock is decremented with a conditional update so two buyers
  cannot oversell the last item
- `Idempotency-Key` header is required on order creation; the same
  key from the same user returns the original order instead of
  creating a second one
- Payment goes through `IPaymentGateway`. The mock implementation
  succeeds for the token `tok_success` and fails for `tok_fail`
- Status flow: Paid → Shipped → Delivered; Paid or Pending →
  Cancelled (cancelling restores stock); no other transitions

## Implementation

### Customer endpoints (Bearer)

| Method | Route               | Notes                                           |
| ------ | ------------------- | ----------------------------------------------- |
| POST   | `/api/orders`       | Body: shipping address, `paymentToken`; header `Idempotency-Key`; returns 201 with `OrderDto` |
| GET    | `/api/orders`       | The caller's orders, newest first, paged        |
| GET    | `/api/orders/{id}`  | 404 if the order belongs to someone else        |

- Empty cart or unavailable items return 400 with a clear error
  code; insufficient stock returns 409 listing the affected
  products; payment failure returns 402-style ProblemDetails with
  code `payment_failed` and creates no order

### Admin endpoints (policy `AdminOnly`)

| Method | Route                              | Notes                              |
| ------ | ---------------------------------- | ---------------------------------- |
| GET    | `/api/admin/orders`                | Filter by `status`; paged          |
| GET    | `/api/admin/orders/{id}`           | Full detail including customer     |
| PUT    | `/api/admin/orders/{id}/status`    | Enforces the allowed transitions   |

### Code

- Application: `IOrderService`, `IPaymentGateway`, DTOs,
  validators (shipping address fields required, country is a
  2-letter code)
- Infrastructure: `OrderService`, `MockPaymentGateway`
- Api: `OrdersController`, `AdminOrdersController`
- Add a migration only if the model needs a change

## Do not

- Integrate a real payment provider
- Accept prices or totals from the client
- Add frontend code

## Verification

- [ ] Successful checkout creates the order, stores snapshots,
      decrements stock, and clears the cart
- [ ] A later price change does not alter an existing order
- [ ] `tok_fail` returns `payment_failed` and leaves stock and cart
      unchanged
- [ ] Repeating the same `Idempotency-Key` returns the same order
      and does not decrement stock twice
- [ ] A concurrency test shows two buyers cannot both buy the last
      unit
- [ ] A user cannot read another user's order (404); non-admins get
      403 on admin endpoints
- [ ] Invalid status transitions return 409; cancelling restores
      stock
- [ ] `dotnet build backend` and `dotnet test backend` pass
- [ ] `progress-tracker.md` updated