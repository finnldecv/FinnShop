# 02 Database Model

Read the files in `context/` first, then implement exactly as specified.

## Goal

Create the domain entities, the EF Core DbContext with Identity, the
first migration, and idempotent seed data.

## Scope

Backend only. No endpoints. Auth endpoints come in spec 03.

## Design decisions

- All primary keys are `Guid` (generated in code)
- Money columns are `decimal(18,2)`
- `ApplicationUser : IdentityUser<Guid>` and the DbContext live in
  Infrastructure; Domain entities refer to users by `UserId`
- Use fluent configuration classes (`IEntityTypeConfiguration<T>`),
  not data annotations
- Timestamps are UTC (`DateTimeOffset`)

## Implementation

### Entities (Domain)

- `Category`: Id, Name, Slug (unique)
- `Product`: Id, CategoryId, Name, Slug (unique), Description,
  Price, StockQuantity, ImagePath (nullable), IsActive, CreatedAt,
  UpdatedAt
- `Cart`: Id, UserId (unique, one cart per user), UpdatedAt
- `CartItem`: Id, CartId, ProductId, Quantity; unique on
  (CartId, ProductId)
- `Order`: Id, UserId, Status, Subtotal, Total, ShippingFullName,
  ShippingLine1, ShippingLine2, ShippingCity, ShippingPostalCode,
  ShippingCountry, IdempotencyKey, CreatedAt, UpdatedAt
- `OrderItem`: Id, OrderId, ProductId, ProductName, UnitPrice,
  Quantity, LineTotal (a snapshot, per the architecture invariants)
- `OrderStatus` enum: Pending, Paid, Shipped, Delivered, Cancelled

### Infrastructure

- Packages: EF Core, Npgsql provider, Identity EF store, EF Design
  (design-time package in Api for tooling)
- `ApplicationUser` with `FullName` and nullable saved shipping
  address fields
- `AppDbContext : IdentityDbContext<ApplicationUser,
  IdentityRole<Guid>, Guid>`
- Foreign keys: Cart and Order to user; CartItem to Cart and
  Product; OrderItem to Order. Deleting a Cart cascades to its
  items; products referenced by order items cannot be hard-deleted
- Indexes: Product(CategoryId), Product(Slug), Order(UserId,
  CreatedAt descending), unique Order(UserId, IdempotencyKey)
- Register the DbContext in `AddInfrastructure` using the
  `ConnectionStrings:Default` setting
- Create the first migration `InitialCreate`

### Seeding

- A `DbSeeder` that is safe to run repeatedly
- Roles `Admin` and `Customer`
- One admin user whose email and password come from configuration
  (`Seed:AdminEmail`, `Seed:AdminPassword`, set through user
  secrets); skip creating it if the settings are missing
- 5 categories and about 20 products with realistic names, prices,
  and stock; images can be null
- Run the seeder on startup in Development only

## Do not

- Add controllers, auth endpoints, or services
- Edit any existing migration after creating it

## Verification

- [ ] Migration applies to a fresh local database
- [ ] Running the seeder twice creates no duplicates
- [ ] Tests (using an in-memory or test PostgreSQL database) check
      that the unique constraints and the order item snapshot fields
      exist
- [ ] `dotnet build backend` and `dotnet test backend` pass
- [ ] `progress-tracker.md` updated