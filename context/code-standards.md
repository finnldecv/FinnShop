# Code Standards

## General

- Keep modules small and single-purpose
- Fix root causes; do not layer workarounds
- Do not mix unrelated concerns in one class, component, or endpoint
- Do not refactor code outside the current unit's scope
- Prefer clear names over comments; comment only the "why"
- Never commit secrets, `.env` files, or connection strings

## C# and .NET

- Nullable reference types are enabled; the build has no warnings
- Use file-scoped namespaces and one public type per file
- Async methods end in `Async` and accept a `CancellationToken`
- Use constructor injection; no service locator or static state
- Use `record` types for DTOs
- Validate request DTOs with FluentValidation before any logic runs
- Use `decimal` for money; convert to cents only with `Money.ToCents`
- Each feature maps its endpoints in `Features/<Feature>/<Feature>Endpoints.cs`, with one `MapGroup` per route prefix
- Status properties have no public setter; change them only through entity methods or a conditional `ExecuteUpdateAsync` that checks the current status
- List queries project to DTOs with `Select` and use `AsNoTracking`; do not use `Include` in list endpoints

## Tests

- Use xUnit and FluentAssertions
- Integration tests run through `WebApplicationFactory` against a Testcontainers PostgreSQL database, with Stripe replaced by a fake `IStripeGateway`
- Name tests `Method_Condition_ExpectedResult`
- Every endpoint has tests for:
  - the success case
  - 400 for invalid input, where the endpoint takes input
  - 401 where sign-in is required
  - 403 where a role or an Approved seller profile is required
  - 404 for a missing resource and for another user's resource
  - 409 wherever the spec defines a conflict

## TypeScript

- Strict mode is required throughout the project
- Avoid `any`; use explicit interfaces or narrowly scoped types
- Use `unknown` for external input and narrow or validate it at system boundaries
- Use named exports; default exports only for route-level pages
- Do not hand-write types that the generated API types already provide

## React

- Use function components and hooks only
- Fetch data only through TanStack Query hooks that live in the feature's `api` folder
- Keep components presentational where possible; put logic in hooks
- Every data view handles loading, empty, and error states
- Use semantic HTML, label every form field, and give icon-only buttons an `aria-label`
- Protect routes with a route guard component, not inline checks
- Render user-written text (product descriptions, reviews) as plain text; never use `dangerouslySetInnerHTML`
- Disable a submit button while its mutation is in flight

## Styling

- Use the CSS custom property tokens from `ui-context.md` through Tailwind utility names; no hardcoded hex values in components
- Follow the border radius scale in `ui-context.md`
- Build mobile first; add breakpoints upward
- Use shadcn/ui components for primitives; do not edit files in `components/ui`

## API Endpoints

- Route prefixes:
  - Public: `/api/products`, `/api/categories`, `/api/health`
  - Signed-in user: `/api/me`, `/api/cart`, `/api/orders`, `/api/reviews`, `/api/seller-applications`
  - Approved seller: `/api/seller/...`
  - Admin: `/api/admin/...`
  - Auth: `/api/auth/...`
  - Stripe: `/api/stripe/webhook`
- Validate and parse request input before any logic runs
- Enforce authentication, role, and ownership before any read of private data and before any mutation
- Return consistent shapes: DTOs on success, ProblemDetails on error
- Use correct status codes: 201 with `Location` on create, 204 on remove, 400 validation, 401, 403, 404 (also for another user's resource), 409 for conflicts, 503 when Stripe is unavailable
- List endpoints are paged, return a total count, and cap `pageSize` at 48

## Data and Storage

- All data belongs in PostgreSQL; there is no file storage, and product images are URLs
- Add indexes for fields used in filters, sorting, and joins
- Enforce money, quantity, and rating rules with CHECK constraints as well as validators
- Never edit an existing migration; add a new one
- Seed data lives in a dedicated seeder and is safe to run twice

## File Organization

- `src/FinnShop.Api/Domain/` — Entities and enums
- `src/FinnShop.Api/Data/` — DbContext, entity configurations, migrations, seeder
- `src/FinnShop.Api/Features/<Feature>/` — Endpoints, DTOs, validators, and services for one feature
- `src/FinnShop.Api/Common/` — Shared helpers
- `tests/FinnShop.Api.Tests/<Feature>/` — Integration tests for one feature
- `web/src/features/<name>/` — Feature pages, components, hooks, API hooks, and types
- `web/src/components/ui/` — shadcn/ui components (generated)
- `web/src/api/generated/` — Generated API types (do not edit)
- `web/src/lib/` — Shared utilities
- `context/feature-spec/` — One spec file per implementation unit, named `NN-short-name.md`
