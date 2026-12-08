# 05 Frontend Foundation

Read the files in `context/` first, then implement exactly as specified.

## Goal

Set up the frontend tooling, theme, routing, API client, and
authentication so feature units can be added on top.

## Scope

Frontend only. Requires the API from specs 01 to 04 to be running
for client generation.

## Design decisions

- Access token lives in memory only; the refresh cookie is handled
  by the browser
- All HTTP goes through one API wrapper that adds the bearer token
  and tries one silent refresh on a 401
- Types come from the generated client; do not hand-write DTO types
- Colors, fonts, and radii follow `ui-context.md` exactly

## Implementation

### Tooling

- Dependencies: Tailwind CSS, shadcn/ui (initialize and add:
  button, input, label, card, skeleton, dialog, dropdown-menu,
  sonner), Lucide React, React Router, TanStack Query,
  react-hook-form with zod, openapi-typescript
- Dev dependencies: Vitest, Testing Library, jsdom, ESLint,
  Prettier
- Scripts: `dev`, `build`, `typecheck`, `lint`, `test`, `gen:api`
  (generates `src/api/generated` from
  `http://localhost:<port>/openapi/v1.json`)
- Vite dev proxy: `/api` and `/uploads` to the local API, so the
  browser calls the same origin
- Path alias `@/` for `src/`; TypeScript strict mode on

### Theme

- Define the CSS variables from `ui-context.md` in `src/index.css`
  and map them in the Tailwind theme; load Inter

### App structure

- `src/lib/api.ts`: fetch wrapper, token store, silent refresh
- `src/lib/queryClient.ts`
- `src/features/auth/`: `AuthProvider`, `useAuth`, login page,
  register page, `RequireAuth` and `RequireAdmin` route guards
- `src/components/layout/`: storefront layout (navbar with logo,
  search box placeholder, account menu; footer)
- Routes: `/` (placeholder home), `/login`, `/register`, and a 404
  page; an error boundary at the root
- On load, try a silent refresh to restore the session
- After login, return the user to the page they came from

### Tests

- Vitest setup file
- Tests for the guards (redirect when anonymous, 403-style message
  when not admin) and for the login form validation

## Do not

- Build catalog, cart, checkout, or admin pages
- Hand-edit files in `src/components/ui` or `src/api/generated`
- Use `fetch` directly in components

## Verification

- [ ] `npm run gen:api` generates the client from the running API
- [ ] A user can register, log out, log in, refresh the page, and
      stay signed in
- [ ] `/admin` redirects anonymous users to login and blocks
      Customers (guard test)
- [ ] `npm run typecheck`, `npm run lint`, `npm test`, and
      `npm run build` pass
- [ ] The layout works at 360px width
- [ ] `progress-tracker.md` updated