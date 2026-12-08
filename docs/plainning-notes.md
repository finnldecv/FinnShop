# FinnShop: MVP cut to 12 units

## Context
The full design (interview, user flows, data model, risk review) is too much for one person working with an AI coding agent to ship first. This cut keeps the main thing to learn: **a multi-seller catalog → cart → Stripe payment → order split by seller → shipping → reviews**. It fits in **12 small units**. Each unit is one branch, about one agent session, and leaves the app running with tests passing. Everything else is listed as out of scope below. `d:\Code\FinnShop` is empty and not yet a git repository.

## Decisions that change earlier answers
1. **Login uses cookies, not JWT.** ASP.NET Identity's built-in login endpoints (`AddIdentityApiEndpoints` + `MapIdentityApi`, cookie mode) sit behind the Vite dev proxy, so the frontend and API share one origin. This removes a whole unit of refresh-token work and the token-theft risk (review risk #7). JWT is moved to out of scope.
2. **Multi-vendor stays, in a thin form.** Seller applications, admin approval and splitting orders by seller stay in. Payouts, platform fees and admin moderation are out.
3. **One image URL per product, no uploads.** This removes the upload risk (review risk #9).
4. **Login is required before adding to the cart.** No logged-out cart and no merge step.
5. **Stripe Checkout collects the shipping address.** No address form and no address book.
6. **No stored totals or averages.** Lowest price and average rating are calculated when read, so they can't drift. This is fast enough at MVP data sizes.

## Ground rules for every unit
- One unit is one branch and roughly one agent session. Aim for a change under about 500 lines, plus its tests.
- A unit is done when `dotnet test` passes, `npm run build` passes, the app runs, and the unit's "Done when" checks pass.
- API structure: a single project organized by feature folders, using minimal APIs. Every endpoint takes and returns its own DTOs, never entities, and is validated with FluentValidation.
- Every seller or customer query filters by the logged-in user **inside the query**. Other people's resources return 404.
- Stripe is called only through an `IStripeGateway` interface, so tests can swap in a fake.

## The 12 units

**1. Project skeleton**
- `git init` and a solution containing `src/FinnShop.Api` and `tests/FinnShop.Api.Tests`. The tests use xUnit, WebApplicationFactory and Testcontainers, which starts a throwaway Postgres for each test run.
- `web/`: Vite + React + TypeScript, React Router, TanStack Query, and a dev proxy sending `/api` to the API.
- `docker-compose.yml` for Postgres. EF Core with Npgsql and the model-wide settings: money as `numeric(18,2)`, enums stored as strings, IDs from `Guid.CreateVersion7()`.
- A first database migration and `GET /api/health`.
- **Done when:** after `docker compose up`, the API and web app both run, the home page shows "healthy", and one integration test passes against the Postgres container.

**2. Accounts & roles**
- Identity with the roles Customer, Seller and Admin, and cookie login.
- `GET /api/me` returns the user and their roles. An admin account is seeded from user-secrets.
- Account lockout, and rate limiting on login and register.
- React: register, login and logout pages, an auth context, and routes that require login.
- **Done when:** register → log in → reload the page and still be logged in → log out works. Repeated wrong passwords lock the account. The seeded admin can log in.

**3. Seller onboarding**
- `SellerProfile` with status Pending, Approved or Rejected. Customers get an "Apply to sell" form.
- An admin page lists pending applications. Approve adds the Seller role and updates the user's Identity security stamp, so their session picks up the new role. Reject records a reason.
- The Seller policy checks in the database that the profile is `Approved`.
- **Done when:** apply → admin approves → the seller menu appears. Pending or rejected users get 403 from seller endpoints. A non-admin who tries to approve gets 403.

**4. Catalog model + seller product API**
- `Category`: a fixed list seeded in the database, with no admin screen.
- `Product`: SellerId, CategoryId, Name, Slug, Description, ImageUrl, and Status of Draft, Active or Archived.
- `ProductVariant`: Sku (unique), Size, Color, Price (CHECK > 0), StockQuantity (CHECK ≥ 0), IsActive. Unique on `(ProductId, Size, Color)`.
- `/api/seller/products`: create, read, update and archive products and their variants, limited to the seller's own products.
- **Done when:** tests show a seller can manage their own products, seller B gets 404 on seller A's product, and an invalid price or stock returns 400.

**5. Seller product screens**
- "My products" list, and a create/edit form with one row per variant (size, color, SKU, price, stock).
- Publish/unpublish and archive buttons.
- **Done when:** a seller can create a product with 3 variants and publish it entirely through the UI.

**6. Storefront listing, search & filters**
- `GET /api/products` returns active products from approved sellers. It supports:
  - keyword search `q`, using a generated `tsvector` column with a GIN index
  - filters: category, price range, sizes and colors, matching only active variants
  - sorting by newest or price, where price is the lowest active variant price, calculated in the query
  - `pageSize` capped at 48
- The query selects straight into DTOs with no change tracking.
- React: a product grid for home and category pages, a search box and a filter sidebar, all kept in the page address.
- **Done when:** there is one test per filter plus a page-size cap test, and the browser's Back button keeps the filters.

**7. Product page**
- `GET /api/products/{slug}` returns active variants, the seller name, and the average rating and review count, calculated when read.
- A size/color picker where sold-out options are disabled and low stock shows "Only N left", plus a quantity selector and an "Add to cart" button.
- **Done when:** picking a size and color updates the price and stock shown, and a product with every option sold out shows "Sold out".

**8. Cart**
- `CartItem`: UserId, VariantId, Quantity (CHECK > 0) and PriceWhenAdded, unique on `(UserId, VariantId)`.
- `/api/cart` endpoints to get, add, update and remove items. Each line reports its current price, whether the price changed, available stock and whether it's sold out.
- Lines are grouped by seller, with a flat shipping fee per seller from configuration. Quantity must be 1–10 and no more than the stock.
- React cart page shows warnings. Checkout is disabled while any line is a problem.
- **Done when:** tests show a changed price is flagged, a sold-out item is flagged, quantities 0, −1 and 11 are rejected, and another user can't change my cart lines.

**9. Place Order → Stripe Checkout**
- New tables: `Order`, `SellerOrder`, and `OrderItem`, which holds the copied product name, SKU, size, color, image and price.
- `POST /api/orders` takes `IdempotencyKey` and `ExpectedTotal`. In one transaction it:
  - loads the variants sorted by ID
  - holds stock with an update that only succeeds if enough stock is left
  - returns 409 if stock is short or the total changed
  - creates the order and seller orders, copying prices into the order items
- After commit, it creates the Stripe payment page with:
  - idempotency key = order ID
  - expiry in 30 minutes
  - line items built from the copied prices, plus one shipping line per seller
  - shipping address collection
  - the order ID in the session's metadata
- A `ToCents` helper converts amounts, and the code checks that the line items add up to the grand total. If Stripe fails, the order is expired and its stock released straight away.
- A partial unique index allows only one unpaid order per customer. If one exists, the API returns 409 with **Resume** (the existing Stripe link) and **Cancel**. Cancel asks Stripe to expire the page, and unit 10's webhook then releases the stock.
- React: checkout review page, a Place Order button that disables when clicked, the redirect to Stripe, and a "Payment not completed" page.
- **Done when:** tests show:
  - posting twice with the same key creates one order
  - two orders racing for the last unit: only one succeeds
  - a changed price returns 409
  - if Stripe throws, the stock is restored

**10. Stripe webhook + expiry**
- `POST /api/stripe/webhook` checks Stripe's signature against the raw request body. In one transaction it inserts a `ProcessedStripeEvent` row, and a repeated event ID is a no-op that returns 200.
- On `completed`, it checks payment is `paid` and that the session ID, amount and currency match the order. Then, only if the order is still unpaid, it marks the order and its seller orders Paid, copies the shipping address and empties the cart.
- If anything doesn't match, or the order is no longer unpaid, it flags `NeedsRefund` instead.
- On `expired`, it moves the order from unpaid to Expired, only if still unpaid, and releases the stock.
- A `BackgroundService` runs every minute and calls the same expire method for unpaid orders more than 5 minutes past `ReservationExpiresAt`.
- The success page checks the order status until it's Paid.
- **Done when:**
  - Tests show an unsigned request gets 400, a repeated event is handled once, a race between expiry and payment releases stock at most once, and a wrong amount is flagged `NeedsRefund`.
  - A manual run with the Stripe CLI (`stripe listen --forward-to localhost:<port>/api/stripe/webhook`) and the 4242 test card ends with the order Paid.

**11. Order views & fulfillment**
- **Customers:** `/api/me/orders` list and detail, showing each seller order with its status and tracking number.
- **Sellers:** `/api/seller/orders` shows their seller orders from Paid onwards, with `MarkShipped(carrier, tracking)` and `MarkDelivered()`. These are entity methods that allow only valid transitions, and a version-conflict check (`xmin`) returns 409.
- **Admin:** `/api/admin/orders` is a read-only list with a status filter and the `NeedsRefund` flag.
- A page for each of the three.
- **Done when:** tests show a seller can't see unpaid or other sellers' orders, Delivered before Shipped returns 400, conflicting simultaneous updates return 409, and a customer gets 404 on someone else's order.

**12. Reviews**
- `Review`: ProductId, CustomerId, OrderItemId (unique), Rating (CHECK 1–5) and Body, unique on `(ProductId, CustomerId)`.
- Posting a review requires that the caller owns the order item, that its seller order is Delivered, and that the product isn't the caller's own.
- The product page shows reviews, paged, and the average. Order detail shows "Write review" on delivered items. Review text is displayed as plain text.
- **Done when:** tests show a review on an undelivered item is rejected, a second review returns 409, and another customer's order item returns 404.

## Data model after the cut
- **Kept:** AppUser (Identity + roles), SellerProfile, Category, Product, ProductVariant, CartItem, Order, SellerOrder, OrderItem, Review, ProcessedStripeEvent.
- **Removed:**
  - RefreshToken and Address
  - ProductImage, replaced by `Product.ImageUrl`
  - StockMovement
  - OrderStatusHistory, replaced by `PaidAt`, `ShippedAt` and `DeliveredAt`
  - SellerPayout
  - the fields `PlatformFee`, `MinPrice`, `AverageRating` and `ReviewCount`

## Out of scope (post-MVP)
- **Accounts:** JWT + refresh tokens, email confirmation, password reset, profile editing, address book, guest checkout, social login.
- **Sellers & admin:** seller store pages, seller suspension, admin hiding products, admin order actions (change status, cancel), a category admin screen (categories are seeded), user management, dashboards and stats.
- **Catalog:** image uploads, multiple images, rich-text descriptions, wishlist, related products, stock history.
- **Money:** refunds (`NeedsRefund` is only a flag; refunds are done by hand in the Stripe dashboard), seller payouts, platform fee, Stripe Connect, per-seller shipping rates, coupons, tax, multiple currencies, customers cancelling paid orders, returns.
- **Ops & quality:** emails, order status timeline, the background job asking Stripe for payment status, deployment, CI, frontend unit tests and end-to-end browser tests, load testing with seeded data, caching, Content Security Policy headers.

## Review risks: where each is handled
| # | Risk | Handled in |
|---|---|---|
| 1 | Access to other users' data | Queries filtered by user in units 4, 8, 11 and 12, with 404 tests |
| 2 | Fake payment confirmation | Unit 10: signature check and amount/session check |
| 3 | Database and Stripe disagree | Unit 9: undo on Stripe failure. Unit 10: background expiry job. *Accepted gap:* the job doesn't ask Stripe for status |
| 4 | Stock released twice | Units 9 and 10: change the row only if still unpaid; lock variants in sorted order |
| 5 | Lost updates / invalid status changes | Unit 11: entity methods and the `xmin` version check |
| 6 | Tampered input / rounding | Units 8 and 9: DTOs, CHECK constraints, `ToCents` and the sum check |
| 7 | Token theft | Avoided by cookie login (unit 2) |
| 8 | Login abuse / stock hoarding | Unit 2: rate limits and lockout. Unit 9: one unpaid order per customer and quantity caps. *Accepted gap:* no email confirmation |
| 9 | Upload attacks | Avoided: image URLs only |
| 10 | Slow queries / drifting counts | Unit 6: direct DTO queries and the page cap. Nothing stored, so nothing can drift |

## Files to be created
`src/FinnShop.Api/` (`Program.cs`, `Data/AppDbContext.cs`, `Features/{Auth,Sellers,Catalog,Cart,Orders,Payments,Reviews}/`), `tests/FinnShop.Api.Tests/`, `web/src/` (`pages/`, `api/`, `auth/`), `docker-compose.yml`, `docs/` (user flows, data model, design review).

## Verification
- Each unit: its "Done when" checks, plus `dotnet test` and `npm run build`.
- MVP complete: one manual end-to-end run:
  1. User A applies to sell and the admin approves.
  2. A lists a product with variants.
  3. Seller B does the same.
  4. Customer C searches and filters, adds items from both sellers, and pays with card 4242. The order becomes Paid and splits into two seller orders.
  5. A and B each mark theirs Shipped, then Delivered.
  6. C reviews both products.
  7. The admin sees the order.
