# 01 Solution Wiring

Read the files in `context/` first, then implement exactly as specified.

## Goal

Make the backend solution build, run, and test cleanly, and add the
cross-cutting plumbing every later unit relies on. No features yet.

## Scope

Backend and local database only. The four projects (Api,
Application, Domain, Infrastructure) already exist under
`backend/src` from scaffolding.

## Implementation

### Solution and references

- Add all projects, including the test projects below, to
  `backend/Shop.sln`
- References: Api → Application and Infrastructure; Infrastructure →
  Application; Application → Domain; Domain references nothing
- Add `backend/Directory.Build.props` with `net9.0`, nullable
  enabled, implicit usings, and warnings treated as errors
- Remove template sample code (for example `WeatherForecast`)

### Packages

- Application: FluentValidation and its dependency injection
  extensions
- Test projects: xUnit, FluentAssertions, and
  `Microsoft.AspNetCore.Mvc.Testing` (API tests only)
- Add only packages needed for the items in this spec

### Api plumbing

- Controllers enabled; built-in OpenAPI document served at
  `/openapi/v1.json` in Development only
- CORS policy named `Frontend` reading `Cors:AllowedOrigins` from
  configuration (default `http://localhost:5173`), allowing
  credentials, specific methods, and specific headers
- ProblemDetails for all errors: a global exception handler returns
  500 ProblemDetails without stack traces outside Development;
  model validation errors return 400 ValidationProblemDetails
- Health check endpoint `GET /health`
- `AddApplication()` and `AddInfrastructure(IConfiguration)`
  extension methods (empty bodies are fine) called from `Program.cs`
- `appsettings.json` contains placeholders only; no secrets

### Local database

- `docker-compose.yml` at the repo root with a `db` service
  (`postgres:16`), a named volume, and port 5432
- Credentials come from a gitignored `.env`; commit `.env.example`

### Tests

- `backend/tests/Shop.Application.Tests`
- `backend/tests/Shop.Api.Tests` with tests for `GET /health` → 200
  and an unknown route → 404

### Docs

- Add a "Run locally" section to `README.md` with the commands for
  the database, API, and tests, and how to set user secrets

## Do not

- Create entities, a DbContext, migrations, or any endpoint besides
  `/health`
- Touch anything under `frontend/`

## Verification

- [ ] `dotnet build backend` succeeds with zero warnings
- [ ] `dotnet test backend` passes
- [ ] `dotnet run --project backend/src/Api` starts; `/health`
      returns 200; `/openapi/v1.json` loads in Development
- [ ] `docker compose up -d db` starts PostgreSQL
- [ ] No secrets are committed
- [ ] `progress-tracker.md` updated