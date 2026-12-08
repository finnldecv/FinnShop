# 13 Deployment

Read the files in `context/` first, then implement exactly as specified.

## Goal

Harden the API for production, containerize both apps, add
continuous integration, and document how to deploy.

## Scope

Infrastructure files, CI, and small backend hardening changes. No
product features.

## Design decisions

- Database migrations run as an explicit deployment step, not
  automatically when the API starts in production
- The seeder never runs in production
- All configuration comes from environment variables; nothing
  environment-specific is baked into images
- Hosting target is an open question; build for any container host

## Implementation

### Backend hardening

- Rate limiting on auth endpoints is verified and configured from
  settings
- Security headers (`X-Content-Type-Options`, `X-Frame-Options`,
  `Referrer-Policy`) and HSTS outside Development
- CORS origins come from `Cors:AllowedOrigins` and must be set
  explicitly in production
- Refresh cookie uses `Secure` and the production domain settings
- Startup fails fast with a clear message if `Jwt:Key` or the
  connection string is missing
- Uploads directory is configurable and documented as needing a
  persistent volume (or later a cloud storage implementation)

### Containers

- `backend/Dockerfile`: multi-stage build, runs as a non-root user,
  exposes the API port, includes a health check using `/health`
- `frontend/Dockerfile`: multi-stage build producing static files
  served by nginx, with SPA fallback to `index.html` and
  `/api` and `/uploads` proxied to the API
- `docker-compose.prod.yml` example wiring db, api, and web
  together using environment variables from a `.env` file
- `.dockerignore` files for both apps

### Continuous integration (GitHub Actions)

- Backend job: restore, build with warnings as errors, test
- Frontend job: install, `typecheck`, `lint`, `test`, `build`
- Run on pull requests and pushes to `main`; cache dependencies
- A job that checks `dotnet ef migrations has-pending-model-changes`
  so schema drift is caught

### Documentation

- `docs/DEPLOYMENT.md` with: required environment variables (names
  and descriptions, no values), how to run migrations, how to
  create the first admin user, how to back up the database, and a
  pre-launch checklist

## Do not

- Add product features
- Commit secrets or real hostnames
- Run migrations from application startup in production

## Verification

- [ ] Both images build and run together with the production
      compose file against an empty database
- [ ] After running migrations, the full shopper flow works against
      the containers
- [ ] The API refuses to start without the JWT key
- [ ] CI is green on a pull request
- [ ] `docs/DEPLOYMENT.md` lists every environment variable the
      apps read
- [ ] `progress-tracker.md` updated