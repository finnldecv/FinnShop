# 10 Checkout and Order History UI

Read the files in `context/` first, then implement exactly as specified.

## Goal

Let a signed-in shopper check out, see a confirmation, and browse
their order history.

## Scope

Frontend only, using the orders API from spec 09. Regenerate the API
client first (`npm run gen:api`).

## Design decisions

- `/checkout` is protected by `RequireAuth`; an empty cart
  redirects to `/cart`
- Totals shown at checkout come from the server cart; the browser
  never calculates them
- One idempotency key (a UUID) is created per checkout attempt and
  reused if the user retries the same submission, so a double click
  cannot create two orders
- Mock payment: a radio group with "Pay now (test)" using
  `tok_success`, and a development-only option "Simulate failed
  payment" using `tok_fail`

## Implementation

- `src/features/checkout/`:
  - `CheckoutPage` with a shipping address form
    (react-hook-form + zod: full name, line 1, line 2 optional,
    city, postal code, 2-letter country), prefilled from the saved
    address when available
  - `OrderSummary` showing lines and the server subtotal
  - `useCreateOrder` mutation sending the `Idempotency-Key` header
- `src/features/orders/`:
  - `OrdersPage` (`/orders`): paged list with date, status badge,
    total
  - `OrderDetailPage` (`/orders/:id`): items with the prices at
    purchase, address, status
  - `OrderConfirmationPage` (`/orders/:id/confirmation`, or the
    detail page with a success banner)
- After success: invalidate the cart query, navigate to the
  confirmation
- Error handling:
  - 409 stock problem: show which products and link to the cart
  - `payment_failed`: show the message and keep the form values
  - Unavailable items: show the message and link to the cart
- Submit button is disabled and shows progress while the request is
  in flight
- Add "Orders" to the account menu

## Do not

- Build admin pages
- Calculate totals or accept payment card data in the browser
- Change the backend

## Verification

- [ ] A shopper can complete an order and see it in the history
- [ ] Double-clicking Place Order creates one order
- [ ] A simulated payment failure keeps the cart and shows the error
- [ ] A stock conflict message links back to the cart
- [ ] Tests cover form validation, the success flow, and the
      failure messages
- [ ] `npm run typecheck`, `npm run lint`, `npm test`, and
      `npm run build` pass
- [ ] `progress-tracker.md` updated