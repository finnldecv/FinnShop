# 12 Polish

Read the files in `context/` first, then implement exactly as specified.

## Goal

Raise the quality bar across the whole frontend: states,
accessibility, responsiveness, and consistency. No new features.

## Scope

Frontend only. Fix only what the audit below finds.

## Implementation

### Step 1: Audit and record

- Review every page against `ui-context.md` and
  `code-standards.md` and list each finding in
  `progress-tracker.md` under a "Polish findings" heading before
  fixing anything

### Step 2: Fix by category

- States: every data view has a loading skeleton, an empty state,
  and an error state with retry
- Accessibility:
  - Visible keyboard focus on every interactive element
  - All inputs have labels and error messages linked with
    `aria-describedby`
  - Icon-only buttons have `aria-label`
  - Images have meaningful `alt` text
  - Color contrast meets WCAG AA for text
  - Dialogs trap focus and close with Escape
- Responsive: no horizontal scrolling at 360px width on any page;
  tables in the admin area scroll inside their container
- Consistency: replace any hardcoded colors with tokens; one date
  and price format everywhere; consistent button labels and toast
  wording
- Performance: lazy-load route components and images, avoid
  unneeded re-renders in lists, set sensible TanStack Query stale
  times
- Page titles and a meta description on public pages
- Error boundary shows a friendly message and a way back home

### Step 3: Guard against regressions

- Add an automated accessibility check (for example `jest-axe`) to
  the tests of the main pages: catalog list, product detail, cart,
  checkout, login

## Do not

- Add features or change API contracts
- Edit generated files
- Restyle the design system (colors, fonts, radii stay as defined)

## Verification

- [ ] The audit list is empty, or each remaining item is recorded
      as an open question with a reason
- [ ] Accessibility tests pass on the main pages
- [ ] Manual keyboard-only pass: browse, add to cart, check out
- [ ] Manual check at 360px, 768px, and 1280px widths
- [ ] `npm run typecheck`, `npm run lint`, `npm test`, and
      `npm run build` pass
- [ ] `progress-tracker.md` updated