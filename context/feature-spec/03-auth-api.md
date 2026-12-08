# 03 Auth API

Read the files in `context/` first, then implement exactly as specified.

## Goal

Provide registration, login, token refresh, logout, and a "current
user" endpoint using Identity, JWT access tokens, and rotating
refresh tokens.

## Scope

Backend only.

## Design decisions

- Access token: JWT, 15 minutes, returned in the response body and
  kept in memory by the client
- Refresh token: random 64-byte value, valid 7 days, stored only as
  a hash in the database, delivered as an httpOnly cookie
  (`Secure` outside Development, `SameSite=Lax`, path
  `/api/auth`)
- Refresh tokens rotate on every use; reusing an old token revokes
  that user's active refresh tokens
- New registrations always get the `Customer` role; nobody can pick
  a role through the API
- JWT signing key, issuer, and audience come from configuration
  (`Jwt:Key` through user secrets or environment variables)

## Implementation

### Endpoints

| Method | Route                | Auth      | Notes                                   |
| ------ | -------------------- | --------- | --------------------------------------- |
| POST   | `/api/auth/register` | Anonymous | Email, password, full name              |
| POST   | `/api/auth/login`    | Anonymous | Email and password                      |
| POST   | `/api/auth/refresh`  | Cookie    | Rotates the refresh token               |
| POST   | `/api/auth/logout`   | Cookie    | Revokes the refresh token, clears cookie |
| GET    | `/api/auth/me`       | Bearer    | Returns id, email, full name, roles     |

- `register` and `login` return `AuthResponse` (access token, expiry,
  user) and set the refresh cookie
- Wrong credentials return 401 with a generic message (no hint about
  which part was wrong)
- Duplicate email returns 409
- Password policy: at least 10 characters, with a letter and a digit

### Code

- Application: `IAuthService`, request and response DTOs,
  FluentValidation validators, `ITokenService` interface
- Infrastructure: `TokenService` (JWT creation), `RefreshToken`
  entity and configuration, `AuthService`, JWT bearer setup, and a
  new migration `AddRefreshTokens`
- Api: `AuthController`, authentication and authorization
  middleware, a test-friendly role policy named `AdminOnly`
- Rate limit the login and register endpoints (built-in rate
  limiter, per IP)

## Do not

- Add profile editing, password reset, or email confirmation
- Add any product or cart endpoint
- Edit existing migrations

## Verification

- [ ] Register then login works; `me` returns the user with the
      `Customer` role
- [ ] A protected test endpoint returns 401 without a token
- [ ] An `AdminOnly` test endpoint returns 403 for a Customer
- [ ] Refresh rotates the token; reusing the old token fails and
      revokes active tokens
- [ ] Logout invalidates the refresh token
- [ ] Tests cover all of the above plus duplicate email (409) and
      weak password (400)
- [ ] `dotnet build backend` and `dotnet test backend` pass
- [ ] `progress-tracker.md` updated