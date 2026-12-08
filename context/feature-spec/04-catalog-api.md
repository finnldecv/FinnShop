# 04 Catalog API

Read the files in `context/` first, then implement exactly as specified.

## Goal

Public read endpoints for categories and products (with search,
filter, sort, and paging), plus admin endpoints to manage products
and their images.

## Scope

Backend only.

## Design decisions

- Public endpoints return only active products
- "Delete" for admins is a soft delete (`IsActive = false`), because
  order items reference products
- Product URLs use the slug, not the id
- Uploaded images are stored through `IFileStorage` (local disk
  implementation); the database stores only the relative path
- Page size defaults to 12 and is capped at 50

## Implementation

### Public endpoints

| Method | Route                   | Notes                                           |
| ------ | ----------------------- | ----------------------------------------------- |
| GET    | `/api/categories`       | All categories, sorted by name                  |
| GET    | `/api/products`         | Query: `search`, `category` (slug), `minPrice`, `maxPrice`, `sort` (`newest`, `priceAsc`, `priceDesc`, `name`), `page`, `pageSize` |
| GET    | `/api/products/{slug}`  | 404 if missing or inactive                      |

- `search` matches product name and description, case-insensitive
- The list returns `items`, `page`, `pageSize`, and `totalCount`

### Admin endpoints (policy `AdminOnly`)

| Method | Route                             | Notes                                  |
| ------ | --------------------------------- | -------------------------------------- |
| GET    | `/api/admin/products`             | Includes inactive; same paging         |
| POST   | `/api/admin/products`             | Creates; slug generated from the name, made unique |
| PUT    | `/api/admin/products/{id}`        | Updates; slug stays stable unless the name changes and the admin asks to regenerate it |
| DELETE | `/api/admin/products/{id}`        | Soft delete                            |
| POST   | `/api/admin/products/{id}/image`  | Multipart upload                       |

- Validation: name required (max 200), price greater than 0, stock
  0 or more, category must exist
- Image upload: JPEG, PNG, or WebP only, checked by content type and
  file signature, max 2 MB, saved with a generated file name
- Serve uploaded files from `/uploads` as static files with a
  long cache lifetime

### Code

- Application: `ICatalogService`, `IProductAdminService`,
  `IFileStorage`, DTOs, validators
- Infrastructure: service implementations, `LocalFileStorage`
- Api: `CategoriesController`, `ProductsController`,
  `AdminProductsController`

## Do not

- Add cart or order logic
- Add any frontend code
- Return entities or accept prices for existing orders

## Verification

- [ ] Search, category filter, sort, and paging work and are covered
      by tests
- [ ] Inactive products are hidden from public endpoints but visible
      to admins
- [ ] Anonymous callers get 401 and Customers get 403 on every
      `/api/admin` endpoint
- [ ] Invalid image types and oversized files are rejected
- [ ] `/openapi/v1.json` shows all new endpoints with typed
      responses
- [ ] `dotnet build backend` and `dotnet test backend` pass
- [ ] `progress-tracker.md` updated