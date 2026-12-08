# 06 Catalog UI

Read the files in `context/` first, then implement exactly as specified.

## Goal

Build the public storefront pages: home, product list with search,
filters, and paging, and product detail.

## Scope

Frontend only, using the catalog API from spec 04.

## Design decisions

- Search text, category, sort, and page live in the URL query
  string so pages can be shared and the back button works
- Search input is debounced (300 ms)
- Prices use `Intl.NumberFormat` with a single configured currency
  constant
- Layouts follow `ui-context.md`

## Implementation

- `src/features/catalog/api/`: TanStack Query hooks
  (`useProducts`, `useProduct`, `useCategories`) using the
  generated client
- Pages:
  - `/` home with a hero line, a category row, and the newest 8
    products
  - `/products` with search box, category filter, sort select,
    paged grid, and result count
  - `/products/:slug` with image, name, price, stock status,
    description
- Components: `ProductCard`, `ProductGrid`, `ProductFilters`,
  `Pagination`, `Price`, `StockBadge`
- Navbar search box navigates to `/products?search=...`
- Every view has loading skeletons, an empty state ("No products
  found" with a clear-filters action), and an error state with
  retry
- Product images use a fallback placeholder, a fixed aspect ratio,
  and lazy loading
- Set `document.title` per page
- Out-of-stock products show "Out of stock"

## Do not

- Add the add-to-cart button or any cart logic (spec 08 adds it)
- Change the backend
- Edit generated files

## Verification

- [ ] Search, category filter, sort, and paging work and survive a
      page reload
- [ ] Unknown slugs show a not-found state
- [ ] Component tests cover `ProductCard`, the empty state, and the
      filters updating the URL
- [ ] The grid shows 2, 3, and 4 columns at mobile, tablet, and
      desktop widths
- [ ] `npm run typecheck`, `npm run lint`, `npm test`, and
      `npm run build` pass
- [ ] `progress-tracker.md` updated