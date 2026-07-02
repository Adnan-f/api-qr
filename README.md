# 3D QR Scanner API

ASP.NET Core 8 Web API backend for verifying 3D QR codes against PostgreSQL.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker](https://www.docker.com/) (for PostgreSQL)

## Quick start

```bash
# 1. Start PostgreSQL
docker compose up -d

# 2. Apply migrations (also runs automatically on first API startup)
dotnet ef database update --project src/QrScanner.Infrastructure --startup-project src/QrScanner.Api

# 3. Run the API
dotnet run --project src/QrScanner.Api
```

Swagger UI: http://localhost:5000/swagger (or the port shown in the console)

**API test console:** http://localhost:5000/admin — browser UI to exercise all endpoints (users, QR generate/verify, dashboard, history, auth refresh). Sign in as `admin` for full access, or `agent` for verify/dashboard/history/auth.

Default seeded users:

| Username | Password   | Role  |
|----------|------------|-------|
| admin    | Admin123!  | Admin |
| agent    | Agent123!  | Agent |

## Project structure

```
QrScanner.sln
src/
  QrScanner.Api/            Controllers, Program.cs, middleware, Swagger, JWT, admin UI (wwwroot/admin)
  QrScanner.Application/    DTOs, services, FluentValidation
  QrScanner.Domain/         Entities, enums
  QrScanner.Infrastructure/ DbContext, EF configurations, migrations
tests/
  QrScanner.Tests/          Unit tests for verification logic
docker-compose.yml
```

## Database

Connection string (matches `docker-compose.yml`):

```
Host=localhost;Port=5432;Database=qrscanner;Username=postgres;Password=postgres
```

### Migrations

```bash
# Add a new migration
dotnet ef migrations add MigrationName \
  --project src/QrScanner.Infrastructure \
  --startup-project src/QrScanner.Api \
  --output-dir Migrations

# Apply migrations
dotnet ef database update \
  --project src/QrScanner.Infrastructure \
  --startup-project src/QrScanner.Api
```

## Example API calls

### Login

```bash
curl -s -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"Admin123!"}'
```

Save the `accessToken` from the response.

### Generate QR (Admin)

```bash
curl -s -X POST http://localhost:5000/api/qr/generate \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_ACCESS_TOKEN" \
  -d '{"username":"john.doe","expiresInDays":30}'
```

Returns `{ "id": 1, "hash": "..." }` — encode both into the 3D QR code.

### Verify QR (Agent or Admin)

```bash
curl -s -X POST http://localhost:5000/api/qr/verify \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_ACCESS_TOKEN" \
  -d '{"id":1,"hash":"PASTE_HASH_HERE","deviceInfo":"Pixel 8"}'
```

Possible `status` values: `Valide`, `Invalide`, `Expire`.

## Verification logic

1. Look up `QrRecord` by `id` → read `OwnerUsername`
2. Compute `SHA256(OwnerUsername)` server-side (lowercase hex)
3. Compare with the `hash` from the scanner
4. Check `ExpiresAt` against UTC now
5. Log every attempt to `ScanHistory`
6. Return status and record details

## Tests

```bash
dotnet test
```

## Build

```bash
dotnet build QrScanner.sln
```
