# Deployment

The app is two containers plus PostgreSQL: `api` (ASP.NET Core), `web` (nginx serving the built React app and proxying `/api` and `/uploads` to the API), and `db`. Build for any container host; `docker-compose.prod.yml` is a worked example.

Rules the apps follow:

- Migrations are an explicit deployment step. The API never migrates at startup.
- The seeder runs only in the `Development` environment, never in production.
- All configuration comes from environment variables. Nothing environment-specific is baked into an image.

## Environment variables

ASP.NET Core reads nested settings with a double underscore: `Jwt:Key` is `Jwt__Key`. Lists use an index: `Cors__AllowedOrigins__0`.

### API container (`backend/Dockerfile`)

| Variable | Required | Description |
| --- | --- | --- |
| `ConnectionStrings__Default` | yes | Npgsql connection string. The API refuses to start without it. |
| `Jwt__Key` | yes | Signing key for access tokens, at least 32 bytes, random. The API refuses to start without it. Changing it signs everyone out. |
| `Jwt__Issuer` | no | Token issuer. Default `FinnShop`. |
| `Jwt__Audience` | no | Token audience. Default `FinnShop.Frontend`. |
| `Jwt__AccessTokenMinutes` | no | Access token lifetime. Default 15. |
| `Jwt__RefreshTokenDays` | no | Refresh token lifetime. Default 7. |
| `Cors__AllowedOrigins__0` (`__1`, ...) | yes in production | Public origin of the web app, such as `https://shop.example.com`. In `Production` the API refuses to start with none. |
| `ForwardedHeaders__Enabled` | no | `true` when the API is reachable only through a reverse proxy (the `web` container). Makes the API trust `X-Forwarded-For` and `X-Forwarded-Proto`, so rate limits are per visitor, not per proxy. Never enable it when the API is reachable directly from the internet. Default `false`. |
| `RateLimiting__AuthPermitLimit` | no | Login and register attempts per IP per window. Default 10. |
| `RateLimiting__AuthWindowSeconds` | no | Window length in seconds. Default 60. |
| `Storage__RootPath` | no | Folder for uploaded product images. The image sets `/app/uploads`. Needs a persistent volume. |
| `Auth__RefreshCookieDomain` | no | Cookie `Domain` for the refresh token. Leave unset when the web app and API share one origin (the default setup). |
| `ASPNETCORE_ENVIRONMENT` | no | The image sets `Production`. |
| `ASPNETCORE_HTTP_PORTS` | no | The image sets `8080`. |
| `AllowedHosts` | no | Host filter. Default `*`. |
| `Seed__AdminEmail`, `Seed__AdminPassword` | never in production | Read only by the Development seeder. |

Always sent in production: `Secure`, `HttpOnly`, `SameSite=Lax` on the refresh cookie; `X-Content-Type-Options`, `X-Frame-Options`, and `Referrer-Policy` on every response; HSTS on every environment except Development.

### Migration container (`backend/Dockerfile`, target `migrate`)

| Variable | Required | Description |
| --- | --- | --- |
| `ConnectionStrings__Default` | yes | Connection string of the database to migrate. |

### Web container (`frontend/Dockerfile`)

| Variable | Required | Description |
| --- | --- | --- |
| `API_UPSTREAM` | no | `host:port` of the API as nginx reaches it. Default `api:8080`. |

The frontend has no build-time settings: it calls `/api` on its own origin.

### Compose file (`docker-compose.prod.yml`, from `.env`)

| Variable | Required | Description |
| --- | --- | --- |
| `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_DB` | yes | Database account and name. Avoid `;` and quotes in the password: it goes into a connection string. |
| `JWT_KEY` | yes | Becomes `Jwt__Key`. |
| `PUBLIC_ORIGIN` | yes | Becomes `Cors__AllowedOrigins__0`. |
| `JWT_ISSUER`, `JWT_AUDIENCE` | no | Become `Jwt__Issuer` and `Jwt__Audience`. |
| `AUTH_PERMIT_LIMIT`, `AUTH_WINDOW_SECONDS` | no | Become the `RateLimiting__` settings. |
| `WEB_PORT` | no | Host port for the web container. Default 8080. |

Local development only: `VITE_API_TARGET` (Vite dev proxy target, default `http://localhost:5062`).

## First deployment

1. Copy `.env.example` to `.env` and fill it in. Generate the key with `openssl rand -base64 48`.
2. Start the database:
   ```bash
   docker compose -f docker-compose.prod.yml up -d --build db
   ```
3. Run the migrations (see below).
4. Start everything:
   ```bash
   docker compose -f docker-compose.prod.yml up -d --build
   ```
5. Put a TLS-terminating reverse proxy or load balancer in front of the `web` service. It must forward the original scheme in `X-Forwarded-Proto`, and `PUBLIC_ORIGIN` must be its `https://` address. The refresh cookie is `Secure`, so sign-in will not stick over plain `http` (except on `localhost`).
6. Create the first admin and the categories (below).

Only the `web` container publishes a port. The API and database are reachable only on the compose network.

## Run migrations

Run this on every deployment, before starting the new API version:

```bash
docker compose -f docker-compose.prod.yml --profile migrate run --rm --build migrate
```

The `migrate` target is an EF Core migration bundle: a self-contained executable that applies pending migrations and exits. Without Compose, build and run it directly:

```bash
docker build --target migrate -t shop-migrate backend
docker run --rm -e ConnectionStrings__Default="<connection string>" shop-migrate
```

It is safe to run again when nothing is pending. Take a backup first when a release adds a migration.

## Create the first admin user

There is no seeded admin in production. Register the account through the site (or `POST /api/auth/register`), then promote it in the database:

```bash
docker compose -f docker-compose.prod.yml exec db sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"'
```

```sql
INSERT INTO "AspNetRoles" ("Id", "Name", "NormalizedName", "ConcurrencyStamp")
SELECT gen_random_uuid(), 'Admin', 'ADMIN', gen_random_uuid()::text
WHERE NOT EXISTS (SELECT 1 FROM "AspNetRoles" WHERE "NormalizedName" = 'ADMIN');

INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
SELECT u."Id", r."Id"
FROM "AspNetUsers" u, "AspNetRoles" r
WHERE u."NormalizedEmail" = upper('you@example.com') AND r."NormalizedName" = 'ADMIN'
ON CONFLICT DO NOTHING;
```

Replace `you@example.com` with the registered email. Sign out and in again so the new token carries the role.

The seeder is also what creates categories in development, and there is no category screen yet, so add the first ones the same way (the admin product form needs at least one):

```sql
INSERT INTO "Categories" ("Id", "Name", "Slug") VALUES (gen_random_uuid(), 'Accessories', 'accessories');
```

## Back up the database

```bash
docker compose -f docker-compose.prod.yml exec -T db sh -c 'pg_dump -U "$POSTGRES_USER" -Fc "$POSTGRES_DB"' > shop-$(date +%F).dump
```

Restore into an empty database:

```bash
docker compose -f docker-compose.prod.yml exec -T db sh -c 'pg_restore -U "$POSTGRES_USER" -d "$POSTGRES_DB" --clean --if-exists' < shop-2026-01-01.dump
```

Uploaded images are not in the dump. Back up the `uploads` volume as well (for example `docker run --rm -v finnshop-prod_uploads:/data -v "$PWD":/backup alpine tar czf /backup/uploads.tgz -C /data .`). Keep copies off the host, and test a restore before you need it.

## Uploads

Product images are stored on local disk under `Storage__RootPath` (`/app/uploads` in the image) and served at `/uploads`. Mount a persistent volume there, as the compose file does, or images are lost when the container is replaced. Local disk also means a single API instance; running several needs shared storage or a cloud-storage implementation of `IFileStorage`.

## Continuous integration

`.github/workflows/ci.yml` runs on pull requests and pushes to `main`:

- **backend**: restore, build with warnings as errors, run all tests (Testcontainers starts PostgreSQL).
- **migrations**: `dotnet ef migrations has-pending-model-changes` fails when an entity change has no migration.
- **frontend**: `npm ci`, `typecheck`, `lint`, `test`, `build`.
- **images**: builds the API, migration, and web images.

## Pre-launch checklist

- [ ] `Jwt__Key` is random, at least 32 bytes, stored as a secret, and not shared with any other environment
- [ ] `POSTGRES_PASSWORD` is strong and not the example value
- [ ] `PUBLIC_ORIGIN` is the exact `https://` address users visit
- [ ] The site is served over HTTPS and the proxy sends `X-Forwarded-Proto`
- [ ] `ForwardedHeaders__Enabled` is `true` only because the API is behind the proxy, and the API port is not published
- [ ] The database port is not published to the internet
- [ ] Migrations ran against the production database
- [ ] The first admin exists, and the `Seed__` settings are not set
- [ ] Categories exist
- [ ] The `uploads` volume is persistent and backed up
- [ ] A database backup ran and a restore was tested
- [ ] Registering, signing in and out, adding to the cart, and placing an order work on the live site
- [ ] An image upload shows on the storefront and survives restarting the API container
- [ ] The payment gateway is still the mock (`tok_success` always succeeds): replace it with a real provider before taking real orders
- [ ] CI is green on `main`
