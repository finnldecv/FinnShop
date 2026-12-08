# 11 Admin UI

Read the files in `context/` first, then implement exactly as specified.

## Goal

Give admins screens to manage products and orders.

## Scope

Frontend only, using `/api/admin` endpoints from specs 04 and 09.
Regenerate the API client first (`npm run gen:api`).

## Design decisions

- All `/admin` routes are wrapped in `RequireAdmin`
- The admin area has its own layout: left sidebar (Products,
  Orders) and a content area, as described in `ui-context.md`
- Hiding admin screens in the UI is only convenience; the server
  already enforces authorization

## Implementation

- `src/features/admin/`:
  - `AdminLayout` with sidebar navigation and a link back to the
    store
  - Products (`/admin/products`): table with search, paging,
    status (active or inactive), price, and stock; row actions edit
    and deactivate (with a confirmation dialog)
  - Product form (`/admin/products/new`,
    `/admin/products/:id/edit`): name, category, description,
    price, stock, active toggle, and image upload with preview
    (JPEG, PNG, or WebP, max 2 MB, checked in the browser for
    friendly errors)
  - Orders (`/admin/orders`): table with status filter, paging,
    customer, total, date
  - Order detail (`/admin/orders/:id`): items, address, and a
    status control that offers only the valid next statuses
- Show success and error toasts for every mutation; surface
  server validation errors next to the form fields
- Loading, empty, and error states on every table

## Do not

- Add new backend endpoints or change the API
- Add dashboards, charts, or reports
- Edit generated files

## Verification

- [ ] An admin can create a product with an image, edit it, and
      deactivate it; the storefront reflects each change
- [ ] An admin can move an order from Paid to Shipped to Delivered
      and cancel a Paid order
- [ ] A Customer visiting `/admin` is blocked
- [ ] Tests cover the product form validation, the status control
      showing only valid transitions, and the guard
- [ ] `npm run typecheck`, `npm run lint`, `npm test`, and
      `npm run build` pass
- [ ] `progress-tracker.md` updated