# 07 Cart API

Read the files in `context/` first, then implement exactly as specified.

## Goal

Server-side cart for signed-in users, a merge endpoint for guest
carts, and a public preview endpoint so guests also see
server-calculated prices.

## Scope

Backend only.

## Design decisions

- Each user has one cart; a cart belongs only to its owner
- The cart stores product ids and quantities only; prices are
  always read from the current product at request time
- Quantity per line is 1 to 99 and cannot exceed current stock
- Inactive or out-of-stock products stay in the cart but are
  flagged `isAvailable = false` and excluded from the subtotal
- The preview endpoint takes no state and never writes to the
  database

## Implementation

### Endpoints

| Method | Route                          | Auth      | Notes                                   |
| ------ | ------------------------------ | --------- | --------------------------------------- |
| GET    | `/api/cart`                    | Bearer    | Returns `CartDto`; creates the cart if none exists |
| POST   | `/api/cart/items`              | Bearer    | Body: productId, quantity; adds or increases |
| PUT    | `/api/cart/items/{productId}`  | Bearer    | Body: quantity; sets the quantity       |
| DELETE | `/api/cart/items/{productId}`  | Bearer    | Removes the line                        |
| DELETE | `/api/cart`                    | Bearer    | Clears the cart                         |
| POST   | `/api/cart/merge`              | Bearer    | Body: list of productId and quantity; adds to the cart, capping at stock |
| POST   | `/api/cart/preview`            | Anonymous | Body: list of productId and quantity; returns `CartDto` without saving |

### `CartDto`

- `items`: productId, slug, name, imagePath, unitPrice, quantity,
  lineTotal, availableStock, isAvailable
- `subtotal`, `itemCount`

### Code

- Application: `ICartService`, DTOs, validators
- Infrastructure: service implementation
- Api: `CartController`

## Do not

- Create orders or touch checkout logic
- Trust or accept any price from the client
- Add frontend code

## Verification

- [ ] Add, update, remove, and clear work; totals use current
      product prices
- [ ] A price change by an admin shows in the next cart read
- [ ] Quantity above stock is rejected (400) on add and update;
      merge caps instead of failing
- [ ] One user cannot read or change another user's cart (tests)
- [ ] Preview works anonymously and rejects invalid product ids
- [ ] `dotnet build backend` and `dotnet test backend` pass
- [ ] `progress-tracker.md` updated