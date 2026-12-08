# UI Context

## Theme

Light only. No dark mode in the MVP. The design language is clean and product-focused: white backgrounds, subtle gray surfaces, thin borders, and a single teal accent color for primary actions. Product images carry the visual weight; the interface stays quiet around them. No gradients and no decorative illustrations.

## Colors

Define these tokens as CSS custom properties in `web/src/index.css` and map them in the Tailwind theme. All components must use these tokens; no hardcoded hex values.

| Role               | CSS Variable          | Value     |
| ------------------ | --------------------- | --------- |
| Page background    | `--bg-base`           | `#FFFFFF` |
| Surface            | `--bg-surface`        | `#F8FAFC` |
| Default text       | `--text-default`      | `#0F172A` |
| Muted text         | `--text-muted`        | `#64748B` |
| Primary accent     | `--accent-primary`    | `#0F766E` |
| Text on accent     | `--on-accent`         | `#FFFFFF` |
| Border             | `--border-default`    | `#E2E8F0` |
| Error              | `--state-error`       | `#DC2626` |
| Success            | `--state-success`     | `#15803D` |
| Warning            | `--state-warning`     | `#B45309` |

### shadcn/ui Variables

The generated shadcn/ui components read shadcn's own variable names, and those files are protected. So `index.css` also defines shadcn's variables as aliases of the tokens above. The tokens stay the single source of the values.

| shadcn variable                      | Set to                   |
| ------------------------------------ | ------------------------ |
| `--background`, `--card`, `--popover` | `var(--bg-base)`        |
| `--foreground`, `--card-foreground`, `--popover-foreground` | `var(--text-default)` |
| `--muted`, `--secondary`, `--accent` | `var(--bg-surface)`      |
| `--muted-foreground`                 | `var(--text-muted)`      |
| `--secondary-foreground`, `--accent-foreground` | `var(--text-default)` |
| `--primary`, `--ring`                | `var(--accent-primary)`  |
| `--primary-foreground`               | `var(--on-accent)`       |
| `--border`, `--input`                | `var(--border-default)`  |
| `--destructive`                      | `var(--state-error)`     |

No project token shares a name with a shadcn variable. If the shadcn sidebar component is added, map its `--sidebar-*` variables to the tokens the same way.

## Status Colors

| Status                    | Badge style                          |
| ------------------------- | ------------------------------------ |
| PendingPayment, Expired   | Muted text on surface                |
| Paid, Shipped             | Accent                               |
| Delivered                 | Success                              |
| NeedsRefund               | Error                                |
| Price changed (cart)      | Warning                              |
| Sold out, not enough stock | Error                               |

## Typography

| Role      | Font           | Variable      |
| --------- | -------------- | ------------- |
| UI text   | Inter          | `--font-sans` |
| Code/mono | JetBrains Mono | `--font-mono` |

Headings use font weight 600. Body text is 16px with a 1.5 line height. Prices use tabular numbers.

## Border Radius

| Context           | Class        |
| ----------------- | ------------ |
| Inline / small UI | `rounded-md` |
| Cards / panels    | `rounded-lg` |
| Modals / overlays | `rounded-xl` |

## Component Library

shadcn/ui on top of Tailwind. Components live in `web/src/components/ui/`. Use the CLI to add new components rather than writing them from scratch, and do not edit the generated files. Compose them into feature components under `web/src/features/`.

## Layout Patterns

### Storefront

- Navbar: a top bar with a bottom border holding the logo, search box, cart icon with item count, and an account menu. The account menu shows Orders, then "Apply to sell" or "Seller area" depending on seller status, and "Admin" for the admin.
- Content area with a max width of 1280px, and a simple footer.
- Product listing: a filter sidebar on desktop (category, price range, size, color) and a filter sheet on mobile, a sort select, and paging. Filters live in the page address.
- Product grid: 2 columns on mobile, 3 on tablet, 4 on desktop.
- Product cards: an image with a fixed aspect ratio, name, "from $X" (lowest active variant price), average rating, and seller name. The whole card links to the product page. There is no add-to-cart button on the card, because a size and color must be chosen first.
- Product detail: image on the left and details on the right on desktop; stacked on mobile. Size and color pickers are toggle buttons, with sold-out options disabled. A stock line shows "In stock", "Only N left", or "Sold out". Then a quantity select and Add to cart. Reviews sit below, with the average and a paged list.

### Cart and Checkout

- Cart: line items grouped by seller, each group with its subtotal and shipping fee. Line warnings appear inline under the line. A sticky order summary sits beside the list on desktop. Checkout stays disabled while any line has a problem.
- Checkout review: an order summary grouped by seller and a Place Order button that disables and shows a spinner once clicked. There is no address form; Stripe collects the address.
- Unpaid order conflict: a dialog with "Resume payment" and "Cancel order".
- Confirmation: "Confirming your payment…" with a spinner until the order is Paid, then the order number and a link to the order.
- Payment not completed: a message with "Resume payment" and "Cancel order".

### Orders and Reviews

- Order history: a list of orders showing number, date, total, and a status badge.
- Order detail: one card per seller with a status badge, carrier and tracking number, and its items. Delivered items show "Write review".
- Ratings: five Lucide `Star` icons; filled stars use the accent color.

### Seller and Admin Areas

- Both use a left sidebar for navigation with data tables on the right. On mobile the sidebar becomes a menu sheet.
- Seller pages: My products (table with status), product form (product fields plus an editable table of variant rows with add and remove), and Orders (table with a Mark shipped dialog asking for carrier and tracking number, and Mark delivered).
- Admin pages: Seller applications (approve, or reject with a reason dialog) and Orders (status filter, NeedsRefund badge, read-only detail).

### General

- Modals: centered overlay with a dimmed backdrop.
- Forms: every field has a label; validation errors from ProblemDetails show inline under their field in the error color.
- Every data view has a loading skeleton, an empty state, and an error state with a retry action.
- Mobile first; the layout must work at 360px width.

## Icons

Lucide React. Stroke-based icons only, except filled stars for ratings. Sizes: `h-4 w-4` for inline use, `h-5 w-5` for buttons. Icon-only buttons need an `aria-label`.
