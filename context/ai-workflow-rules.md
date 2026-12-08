# AI Workflow Rules

## Approach

Build this project incrementally using a spec-driven workflow. Context files define what to build, how to build it, and the current state of progress. Feature spec files in `context/feature-spec/` define each implementation unit. Always implement against these specs; do not infer or invent behavior from scratch.

Read the files in `context/` before starting any task, in this order: `project-overview.md`, `architecture.md`, `code-standards.md`, `ai-workflow-rules.md`, `ui-context.md`, `progress-tracker.md`.

## Units and Specs

- The 12 units are listed in `progress-tracker.md`. Work on them in order.
- Each unit has a spec at `context/feature-spec/NN-short-name.md`, for example `01-project-skeleton.md`.
- If the spec for the next unit does not exist, draft it from the unit's description and the other context files, then ask the user to approve it before implementing.
- A spec states the unit's scope, its endpoints and screens, its "Done when" checks, and what it does not include.

## Scoping Rules

- Work on one unit at a time
- Prefer small, verifiable increments over large speculative changes
- Do only what the spec says; do not add extra features, endpoints, or refactors
- Aim for a change of under about 500 lines per unit, plus tests

## Steps Within a Unit

A unit is a vertical slice and may include both API and UI. Implement it in steps:

1. Backend step: schema, endpoints, and tests. Finish with `dotnet build` and `dotnet test` passing.
2. Frontend step: screens that use those endpoints. Finish with the frontend checks passing.

Split a step further if it combines:

- Multiple unrelated API resources (for example products and orders)
- Database schema changes and unrelated feature logic
- Behavior not clearly defined in the context files

If a step cannot be verified end to end quickly, its scope is too broad — split it.

## Handling Missing Requirements

- Do not invent product behavior not defined in the context files
- If a requirement is ambiguous, resolve it in the relevant context file before implementing
- If a requirement is missing, add it as an open question in `progress-tracker.md` and ask before continuing
- If a decision is needed (library choice, data model change), stop and ask rather than choosing silently

## Protected Files

Do not modify the following unless explicitly instructed:

- `web/src/components/ui/*` — generated shadcn/ui components
- `web/src/api/generated/*` — generated API types
- Existing EF Core migrations under `src/FinnShop.Api/Data/Migrations`
- `.env` files, `appsettings.*.json` secrets, and user secrets
- Third-party library internals and lock files, except through the package manager

## Keeping Docs in Sync

Update the relevant context file whenever implementation changes:

- System architecture or boundaries
- Data model or storage decisions
- Code conventions or standards
- Feature scope

## Before Moving to the Next Unit

1. The unit's "Done when" checks pass
2. No invariant defined in `architecture.md` was violated
3. `progress-tracker.md` reflects the completed work
4. `dotnet build` and `dotnet test` pass
5. `npm run typecheck`, `npm run lint`, and `npm run build` pass
6. Results are reported honestly, including anything not verified
