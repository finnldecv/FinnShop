# FinnShop

## Overview

FinnShop is a multi-vendor marketplace for physical goods that come in sizes and colors, such as clothing and shoes. Approved sellers list products. Shoppers browse, search, buy from several sellers with one payment, and review what they received. A platform admin approves sellers and oversees orders. It is a learning and portfolio project built by a solo developer with an AI coding agent, using a spec-driven workflow.

## Goals

1. A shopper finds a product by category, search text, or filters (price, size, color) within three interactions from the home page.
2. A signed-in shopper can fill a cart with items from several sellers, pay once with Stripe (test mode), and see the order in their order history.
3. Every order total is calculated on the server from database prices at the moment of Place Order, and the amount Stripe charges always equals the stored total.
4. Stock is never oversold, even when two shoppers race for the last unit.
5. A seller can list products with variants and ship their part of an order without touching the database.
6. Nobody can read or change another user's cart, orders, or products.

## Users and Roles

| Role     | Who                                            | Can                                                                                              |
| -------- | ---------------------------------------------- | ------------------------------------------------------------------------------------------------ |
| Customer | Any signed-in user                             | Cart, checkout, order history, review delivered items, apply to become a seller                  |
| Seller   | A customer whose seller application is Approved | Manage own products, variants, and stock; see and ship own parts of orders                      |
| Admin    | Platform owner (one seeded account)            | Approve or reject seller applications; view all orders (read-only)                               |

Browsing the catalog needs no account. Adding to the cart and checking out require sign-in.

## Core User Flows

### Shopper

1. Opens the home page and browses categories or the product grid.
2. Searches by keyword and narrows the results with filters for category, price range, size, and color. Filters are kept in the page address.
3. Opens a product page, picks a size and color, and sees that variant's price and stock.
4. Clicks Add to cart. If not signed in, they are sent to sign in or register first.
5. Reviews the cart, grouped by seller, with a flat shipping fee per seller.
6. Clicks Checkout, reviews the order, and clicks Place Order.
7. Pays on the Stripe Checkout page, which also collects the shipping address.
8. Returns to a confirmation page that shows the order once payment is confirmed.
9. Opens order history to see each seller's part with its status and tracking number, and writes a review once an item is delivered.

### Seller

1. A signed-in customer applies to sell with a store name and description.
2. After an admin approves the application, the seller area appears.
3. Creates a product (name, description, category, image URL) with one row per variant (size, color, SKU, price, stock), and publishes it.
4. Sees paid orders for their products, marks each Shipped with a carrier and tracking number, then Delivered.

### Admin

1. Signs in with the seeded admin account.
2. Approves or rejects pending seller applications, giving a reason on reject.
3. Views all orders with a status filter and sees which ones need a manual refund.

## Required Edge-Case Behavior

| Case                         | Behavior                                                                                                                                                                                                                                                                  |
| ---------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Out of stock                 | Sold-out variants are disabled in the picker; a product whose variants are all sold out shows "Sold out". The cart flags sold-out or short lines and blocks checkout until they are fixed. Place Order holds stock with a conditional update; if any line is short, nothing is created and the API returns 409 listing the lines. |
| Price changed while in cart  | The cart shows "Price changed from X to Y" and always totals at the current price. Place Order compares the total the shopper saw with the server's; if they differ it returns 409 and the shopper confirms again. Existing orders keep their copied prices.                   |
| Payment fails or is abandoned | Card declines are handled on Stripe's page. If the shopper leaves Stripe, a "Payment not completed" page offers Resume (the same Stripe page) or Cancel. Unpaid orders expire after 30 minutes and their stock is released. Purchased items leave the cart only after payment succeeds. |
| Double-click on Place Order  | The button disables on click. Each checkout page sends a unique idempotency key, and the same key never creates a second order. A shopper can have only one unpaid order at a time; another Place Order returns 409 with Resume and Cancel.                                      |

## Features (MVP)

### Accounts

- Register, sign in, and sign out with email and password
- Seller application and admin approval
- One seeded admin account

### Catalog

- Products with one image URL, one category, and size/color variants, each with its own SKU, price, and stock
- A fixed, seeded category list
- Product list with keyword search, filters (category, price range, size, color), sorting (newest, price), and paging
- Product page with a variant picker, stock status, seller name, average rating, and reviews

### Seller Product Management

- List, create, edit, publish, unpublish, and archive own products and their variants

### Cart

- Add, change quantity (1 to 10, and never more than stock), and remove items
- Grouped by seller with a flat shipping fee per seller
- Warnings for changed prices and for sold-out or short lines

### Checkout and Orders

- Place Order holds stock, then sends the shopper to Stripe Checkout (test mode)
- One order is split into one seller order per seller
- Order statuses: PendingPayment, Paid, Expired
- Seller order statuses: PendingPayment, Paid, Shipped, Delivered, Expired
- Customer order history and detail
- Seller order list with Mark Shipped and Mark Delivered
- Admin read-only order list with a status filter and a NeedsRefund flag

### Reviews

- Rating from 1 to 5 plus text
- Only for a delivered item the customer bought; one review per product per customer; never on the reviewer's own product

## Scope

### In Scope

- Everything listed under Features (MVP)
- Responsive layout (mobile first)

### Out of Scope

- **Accounts:** JWT and refresh tokens, email confirmation, password reset, profile editing, address book, guest cart and guest checkout, social login
- **Sellers and admin:** seller store pages, seller suspension, admin hiding products, admin order actions (changing status, cancelling), a category admin screen, user management, dashboards and statistics
- **Catalog:** image uploads, multiple images per product, rich-text descriptions, wishlists, related products, stock history
- **Money:** refunds (NeedsRefund is only a flag; refunds are done by hand in the Stripe dashboard), seller payouts, platform fees, Stripe Connect, per-seller shipping rates, coupons and discounts, tax, multiple currencies (USD only), customers cancelling paid orders, returns
- **Operations and quality:** email and notifications, order status timeline, deployment and hosting, CI, frontend unit and end-to-end tests, load testing, caching, Content Security Policy headers, internationalization

## Success Criteria

1. End-to-end run: user A applies to sell and the admin approves. A and a second approved seller B each list a product with variants. Customer C searches and filters, adds items from both sellers, and pays with Stripe test card 4242. The order becomes Paid and splits into two seller orders. A and B mark theirs Shipped, then Delivered. C reviews both products. The admin sees the order.
2. A price changed after an item was added to the cart is flagged in the cart and enforced at Place Order; existing orders keep their original prices.
3. When two shoppers race for the last unit, exactly one order succeeds.
4. Unauthenticated callers get 401 on protected endpoints, a wrong role gets 403, and another user's cart line, order, or product returns 404.
5. `dotnet build`, `dotnet test`, `npm run typecheck`, `npm run lint`, and `npm run build` all pass.
