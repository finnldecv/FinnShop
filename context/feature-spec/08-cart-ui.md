# 08 Cart UI

Read the files in `context/` first, then implement exactly as specified.

## Goal

Let shoppers add products to a cart, view and edit it, and keep it
when they sign in.

## Scope

Frontend only, using the cart API from spec 07. Regenerate the API
client first (`npm run gen:api`).

## Design decisions

- Signed-in users: the server cart is the source of truth, accessed
  through TanStack Query
- Guests: only `{ productId, quantity }` pairs are stored in
  `localStorage`; display data and prices come from
  `POST /api/cart/preview`
- On login or registration, send the guest items to
  `POST /api/cart/merge`, then clear the local storage cart
- One `useCart` hook hides the difference between guest and
  signed-in carts for the components

## Implementation

- `src/features/cart/`:
  - `useCart`, `useAddToCart`, `useUpdateCartItem`,
    `useRemoveCartItem`, `useClearCart`
  - `guestCartStorage.ts` with safe read and write (handle missing
    or corrupted data)
  - `AddToCartButton` (disabled when out of stock; shows a toast on
    success)
  - `CartLine`, `CartSummary`, `QuantityStepper`
- Add `AddToCartButton` to `ProductCard` and the product detail
  page
- Navbar cart icon with a live item count badge
- `/cart` page: line items with image, name, unit price, quantity
  stepper (limited to available stock), remove button, and a
  summary with subtotal and a "Proceed to checkout" button
- Lines flagged unavailable show a warning and cannot be checked
  out until removed
- "Proceed to checkout" goes to `/checkout`; anonymous users are
  sent to login and returned afterwards
- Empty cart state with a link to the catalog
- Loading skeletons and error states as defined in `ui-context.md`

## Do not

- Create the checkout page (spec 10)
- Compute totals in the browser; show the values from the server
- Change the backend

## Verification

- [ ] A guest can add items, reload, and still see them with
      current prices
- [ ] After login the guest items appear in the server cart and
      local storage is cleared
- [ ] Quantity changes and removals update totals from the server
- [ ] Tests cover the guest storage helper, `useCart` merge flow,
      and the empty state
- [ ] `npm run typecheck`, `npm run lint`, `npm test`, and
      `npm run build` pass
- [ ] `progress-tracker.md` updated