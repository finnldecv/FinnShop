# FinnShop

Multi-vendor shop: .NET API (`backend/`) and React frontend (`frontend/`).

## Run locally

Requires the .NET 10 SDK and Docker.

### Database

```bash
cp .env.example .env        # then edit the password
docker compose up -d db
```

### API

Set the connection string once with user secrets (values must match `.env`):

```bash
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=shop;Username=shop;Password=<your password>" --project backend/src/Api
```

Set the JWT signing key (at least 32 characters; the API refuses to start without it):

```bash
dotnet user-secrets set "Jwt:Key" "<a long random string>" --project backend/src/Api
```

Apply the migrations, and optionally set an admin account for the seeder:

```bash
dotnet ef database update -p backend/src/Infrastructure -s backend/src/Api
dotnet user-secrets set "Seed:AdminEmail" "admin@example.com" --project backend/src/Api
dotnet user-secrets set "Seed:AdminPassword" "<a strong password>" --project backend/src/Api
```

In Development, startup seeds roles, categories, products, and the admin (if both `Seed:` settings are set). It is safe to run repeatedly. Migrations are not applied automatically.

Then run:

```bash
dotnet run --project backend/src/Api
```

`GET /health` returns 200. Auth endpoints live under `/api/auth` (`register`, `login`, `refresh`, `logout`, `me`); login and register are rate limited per IP (`RateLimiting:AuthPermitLimit`, default 10 per minute). In Development, the OpenAPI document is at `/openapi/v1.json`.

### Deploy

See [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md): container images, `docker-compose.prod.yml`, environment variables, migrations, backups, and the pre-launch checklist.

### Tests

```bash
dotnet test backend
```

## Run the frontend

```
cd frontend
npm install
npm run dev        # http://localhost:5173, proxies /api and /uploads to http://localhost:5062
npm run gen:api    # regenerate src/api/generated (API must be running)
npm run typecheck && npm run lint && npm test && npm run build
```
