# Architecture Context

## Stack

| Layer          | Technology                                                                     | Role                                                                    |
| -------------- | ------------------------------------------------------------------------------ | ----------------------------------------------------------------------- |
| API framework  | .NET 10 ASP.NET Core, minimal APIs                                             | HTTP API, auth pipeline, validation, OpenAPI document                   |
| Persistence    | EF Core + PostgreSQL (Npgsql)                                                  | All relational data, migrations, full-text search                       |
| Auth           | ASP.NET Core Identity, cookie mode (`AddIdentityApiEndpoints` + `MapIdentityApi`) | Users, the Admin role, sign-in cookie, lockout                        |
| Payments       | Stripe .NET SDK, Stripe Checkout (test mode only)                              | Hosted payment page, webhooks                                           |
| Validation     | FluentValidation                                                               | Request DTO validation                                                  |
| API tests      | xUnit + FluentAssertions + WebApplicationFactory + Testcontainers (PostgreSQL) | Integration tests against a real PostgreSQL database                    |
| Local services | Docker Compose                                                                 | PostgreSQL for development                                              |
| Frontend       | React 19 + TypeScript (Vite)                                                   | Single-page application                                                 |
| Routing        | React Router                                                                   | Client-side routes and route guards                                     |
| Server state   | TanStack Query                                                                 | Fetching, caching, mutations                                            |
| API client     | openapi-typescript + openapi-fetch                                             | Types generated from the API's OpenAPI document; openapi-fetch makes typed calls |
| UI             | Tailwind CSS + shadcn/ui                                                       | Styling and component primitives                                        |

In development the Vite dev server proxies `/api` to the API, so the browser sees one origin. This is what makes the sign-in cookie work without CORS.

## Repository Layout

- `src/FinnShop.Api/` — The only backend project.
  - `Program.cs` — Composition: DI, auth, rate limiting, ProblemDetails, OpenAPI, endpoint mapping.
  - `Domain/` — Entities and enums, including the methods that change status.
  - `Data/` — `AppDbContext`, entity configurations, `Migrations/`, and the seeder.
  - `Features/<Feature>/` — One folder per feature (`Auth`, `Sellers`, `Catalog`, `Cart`, `Orders`, `Payments`, `Reviews`) holding its endpoints, DTOs, validators, and services.
  - `Common/` — Shared helpers: `Money.ToCents`, current-user access, authorization policies, error mapping.
- `tests/FinnShop.Api.Tests/` — Integration tests, one folder per feature, plus a fake `IStripeGateway`.
- `web/` — The frontend.
  - `src/features/<name>/` — One folder per feature (`auth`, `catalog`, `cart`, `checkout`, `orders`, `seller`, `admin`, `reviews`) holding its pages, components, hooks, API hooks, and types.
  - `src/components/ui/` — shadcn/ui generated components. Protected; add new ones with the CLI.
  - `src/api/generated/` — Generated API types. Never edit by hand; regenerate with `npm run gen:api`.
  - `src/lib/` — The API client instance, query client, and shared utilities.
- `docker-compose.yml` — PostgreSQL for development.
- `context/` — Project specs and progress tracking for the agent. `context/feature-spec/` holds one spec per unit.
- `docs/` — Planning notes.

## Data Model

Conventions for every entity:

- IDs are `Guid` values from `Guid.CreateVersion7()`.
- Every `decimal` is `numeric(18,2)`, set once by convention for the whole model.
- Enums are stored as strings.
- Timestamps are `timestamptz`, always UTC.
- `Product`, `ProductVariant`, `Order`, and `SellerOrder` carry a `uint Version` mapped to PostgreSQL's `xmin` for concurrency checks.
- The currency is USD only.

| Entity                 | Key fields                                                                                                                                                                                      | Rules and indexes                                                                                                                                                     |
| ---------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `AppUser` (Identity)   | Email, DisplayName                                                                                                                                                                              | Identity's own tables hold roles                                                                                                                                      |
| `SellerProfile`        | UserId, StoreName, Slug, Description, Status (Pending, Approved, Rejected), RejectionReason, ReviewedAt                                                                                          | Unique `UserId`; unique `Slug`; index on `Status`                                                                                                                     |
| `Category`             | Name, Slug, SortOrder                                                                                                                                                                           | Unique `Slug`; seeded, no admin screen                                                                                                                                |
| `Product`              | SellerId, CategoryId, Name, Slug, Description, ImageUrl, Status (Draft, Active, Archived), SearchVector, CreatedAt                                                                              | Unique `Slug`; `SearchVector` is a generated `tsvector` over Name and Description with a GIN index; index on `(Status, CategoryId)`; archived, never deleted          |
| `ProductVariant`       | ProductId, Sku, Size, Color, Price, StockQuantity, IsActive                                                                                                                                     | Unique `Sku`; unique `(ProductId, Size, Color)`; CHECK `Price > 0`; CHECK `StockQuantity >= 0`. `StockQuantity` is what is available, with held stock already subtracted. Deactivated, never deleted |
| `CartItem`             | UserId, VariantId, Quantity, PriceWhenAdded                                                                                                                                                     | Unique `(UserId, VariantId)`; CHECK `Quantity > 0`. `PriceWhenAdded` only detects price changes; it is never charged                                                  |
| `Order`                | OrderNumber, CustomerId, IdempotencyKey, Status, ItemsSubtotal, ShippingTotal, GrandTotal, Currency, ShippingAddress (owned type, copied from Stripe), StripeSessionId, ReservationExpiresAt, NeedsRefund, PaidAt, CreatedAt | Unique `OrderNumber`; unique `(CustomerId, IdempotencyKey)`; unique `StripeSessionId` (nullable); **partial unique** `(CustomerId) WHERE Status = 'PendingPayment'`; indexes on `(CustomerId, CreatedAt DESC)` and `(Status, ReservationExpiresAt)` |
| `SellerOrder`          | OrderId, SellerId, Status, ItemsSubtotal, ShippingFee, Total, Carrier, TrackingNumber, PaidAt, ShippedAt, DeliveredAt, CreatedAt                                                                | Unique `(OrderId, SellerId)`; index on `(SellerId, Status, CreatedAt DESC)`                                                                                           |
| `OrderItem`            | SellerOrderId, VariantId, ProductName, Sku, Size, Color, ImageUrl, UnitPrice, Quantity, LineTotal                                                                                               | Copied at Place Order and never updated; CHECK `Quantity > 0`; deleting a referenced variant is blocked (`Restrict`)                                                  |
| `Review`               | ProductId, CustomerId, OrderItemId, Rating, Body, CreatedAt                                                                                                                                     | Unique `(ProductId, CustomerId)`; unique `OrderItemId`; CHECK `Rating BETWEEN 1 AND 5`; index on `(ProductId, CreatedAt DESC)`                                        |
| `ProcessedStripeEvent` | EventId (primary key), Type, ProcessedAt                                                                                                                                                        | Lets the webhook skip events it has already handled                                                                                                                   |

Not stored: a product's lowest price, average rating, and review count. Queries calculate them when read, so they can never drift.

### Status Transitions

- `Order`: `PendingPayment` → `Paid` (verified webhook only), or `PendingPayment` → `Expired` (Stripe's expired event, the background job, or a failed Stripe call).
- `SellerOrder`: `PendingPayment` → `Paid` → `Shipped` → `Delivered`, or `PendingPayment` → `Expired` together with its order.

No other transition exists in the MVP.

## Auth and Access Model

- Users sign in with email and password through Identity's built-in endpoints, mapped under `/api/auth` in cookie mode, plus a custom `POST /api/auth/logout` and `GET /api/me`.
- The sign-in cookie is HttpOnly, Secure, and SameSite=Strict. The frontend never sees a token.
- Account lockout applies after repeated failed sign-ins. Rate limits apply to sign-in, register, and Place Order.
- **Customer** means any signed-in user; it is not an Identity role.
- **Seller** means a user whose `SellerProfile.Status` is `Approved`. The seller policy checks this in the database on every seller request, so approval takes effect without signing in again. `GET /api/me` reports it the same way.
- **Admin** is an Identity role, held only by the account seeded from user secrets.
- Every customer and seller query filters by the current user inside the query. Another user's resource returns 404, not 403.
- Admin order endpoints read all orders. In the MVP the admin never changes orders.
- Public endpoints: catalog reads, `GET /api/health`, and the Stripe webhook, which is protected by its signature instead of a sign-in.

## Payment Flow

1. **Place Order**, in one database transaction:
   - Load the cart's variants, sorted by ID so concurrent orders lock rows in the same sequence.
   - Hold stock with a conditional update that succeeds only while `StockQuantity >= quantity`.
   - Return 409 if any line is short or if the recalculated total differs from the `ExpectedTotal` the client sent.
   - Create the `Order` (`PendingPayment`), one `SellerOrder` per seller, and the `OrderItem` copies. Commit.
2. **Create the Stripe Checkout Session** through `IStripeGateway`:
   - Idempotency key = order ID; expiry 30 minutes; line items built from the `OrderItem` copies plus one shipping line per seller; shipping address collection; the order ID in the metadata.
   - Check that the line items in cents add up to `Money.ToCents(GrandTotal)`.
   - Save the session ID and copy its expiry into `ReservationExpiresAt`.
   - If Stripe fails, expire the order, release its stock, and return 503.
3. **Webhook** `POST /api/stripe/webhook`:
   - Verify Stripe's signature against the raw request body.
   - In one transaction, insert a `ProcessedStripeEvent` row. If the event ID already exists, return 200 and do nothing.
   - On `checkout.session.completed`: require `payment_status = paid` and a matching session ID, amount, and currency. Then move the order and its seller orders from `PendingPayment` to `Paid` (only if still pending), copy the shipping address, and remove the purchased variants from the customer's cart. If anything doesn't match, or the order is no longer pending, set `NeedsRefund` instead.
   - On `checkout.session.expired`: move the order from `PendingPayment` to `Expired` (only if still pending) and release its stock.
4. **Background job**, every minute: expire unpaid orders more than 5 minutes past `ReservationExpiresAt`, using the same expire method.
5. **Cancel an unpaid order**: the API asks Stripe to expire the session, and the expired webhook releases the stock. If Stripe reports the session already completed, the shopper is told the order is paid.
6. **Success page**: only reads the order status, repeating the check until it is `Paid`. It never changes data.

Locally, the Stripe CLI forwards webhooks: `stripe listen --forward-to localhost:<port>/api/stripe/webhook`.

## Invariants

1. Endpoint handlers stay thin: they bind and validate input, call a feature service or entity method, and map the result to a DTO. Business rules live in services and entity methods.
2. API requests and responses use DTOs. EF entities are never returned or accepted over HTTP.
3. Prices, line totals, shipping, and order totals are calculated on the server from the database. Prices sent by the client are ignored; `ExpectedTotal` is only compared, never used.
4. An `OrderItem` copies the product name, SKU, size, color, image URL, and unit price at Place Order and is never updated. Order pages, Stripe line items, and totals all read the copy.
5. Holding stock and creating the order run in one database transaction. Stock is decremented only by a conditional update (`StockQuantity >= quantity`), with variants processed in ID order.
6. Only a signature-verified Stripe webhook with a matching session, amount, and currency marks an order Paid.
7. Statuses change only through entity methods or conditional updates that allow the transitions listed above. Stock is released only by the single expire method, and only when its conditional update actually changed the order.
8. Every customer and seller query filters by the current user inside the query; another user's resource returns 404.
9. Stripe is called only through `IStripeGateway`; tests use a fake.
10. Money is `decimal` stored as `numeric(18,2)`, never `double` or `float`. It is converted to cents only through `Money.ToCents`, which rounds half away from zero.
11. All error responses use ProblemDetails (RFC 7807).
12. Existing EF migrations are never edited; schema changes add a new migration.
13. Products and variants are archived or deactivated, never deleted.
14. The frontend never calls `fetch` directly inside components; it uses the generated client through TanStack Query hooks.
15. Secrets (connection string, Stripe secret key, Stripe webhook signing secret, seeded admin password) come from user secrets or environment variables and are never committed. Only Stripe test-mode keys are used.
