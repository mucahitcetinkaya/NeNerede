# NeNerede backend (version 2)

.NET 10 Web API. Layers: `Domain`, `Application`, `Infrastructure`, `Api` (see `../docs/02-MIMARI.md`).
Data access: `IRepository<T>` + Specification ([ADR-004](../docs/adr/004-repository-specification.md)).
Authentication: ASP.NET Core Identity + JWT + rotating refresh tokens ([ADR-005](../docs/adr/005-kimlik-identity-jwt.md)).
Shop owner management and ownership rules: [ADR-006](../docs/adr/006-sahiplik-ve-slug.md).
What changed in this version: see `SURUM-NOTU.md`. Guides: `PROJE-REHBERI.md` (for reading), `YENIDEN-KURULUM.md` (for rebuilding).

## Run

```powershell
# one time: store the connection string on this machine (never commit it)
dotnet user-secrets set "ConnectionStrings:Default" "Server=<server>;User Id=<user>;Password=<password>;Encrypt=True;TrustServerCertificate=True" --project src/NeNerede.Api

dotnet tool restore
dotnet run --project src/NeNerede.Api --launch-profile http
```

In Development the app creates the database if it is missing, applies migrations, seeds provinces, districts,
categories, the three roles and three demo shops. API reference (Scalar): `http://localhost:5100/scalar/v1`

Optional first admin account:

```powershell
dotnet user-secrets set "Seed:AdminEmail" "admin@example.com" --project src/NeNerede.Api
dotnet user-secrets set "Seed:AdminPassword" "<strong password>" --project src/NeNerede.Api
```

## Check that it works

```powershell
dotnet test NeNerede.slnx
.\scripts\smoke-test.ps1 -BaseUrl http://localhost:5100   # needs the API running; creates test accounts
```

## Migrations

```powershell
dotnet tool run dotnet-ef migrations add <Name> -p src/NeNerede.Infrastructure -s src/NeNerede.Api -o Persistence/Migrations
```

Then restart the API. It applies pending migrations in Development.

## Endpoints (v1)

| Method | Path | Auth | Notes |
|---|---|---|---|
| GET | `/health` | none | |
| GET | `/api/v1/cities` | none | 81 provinces |
| GET | `/api/v1/cities/{cityId}/districts` | none | 404 when the city does not exist |
| GET | `/api/v1/categories` | none | active categories |
| GET | `/api/v1/shops?districtId=&categoryId=&page=&pageSize=` | none | `districtId` required |
| POST | `/api/v1/auth/register` | none | role `Customer` or `Owner` |
| POST | `/api/v1/auth/login` | none | |
| POST | `/api/v1/auth/refresh` | none | rotates the refresh token |
| POST | `/api/v1/auth/logout` | none | revokes the refresh token |
| GET | `/api/v1/me` | Bearer | the signed-in user |
| GET | `/api/v1/shops/{slug}` | none | public page of a published shop |
| GET | `/api/v1/owner/shops` | Owner | own shops, drafts included |
| GET | `/api/v1/owner/shops/{shopId}` | Owner | 404 for someone else's shop |
| POST | `/api/v1/owner/shops` | Owner | creates a draft, unique slug |
| PUT | `/api/v1/owner/shops/{shopId}` | Owner | slug does not change |
| PUT | `/api/v1/owner/shops/{shopId}/working-hours` | Owner | all seven days |
| POST | `/api/v1/owner/shops/{shopId}/publish` | Owner | needs phone or WhatsApp |
| POST | `/api/v1/owner/shops/{shopId}/unpublish` | Owner | back to draft |
| DELETE | `/api/v1/owner/shops/{shopId}` | Owner | soft delete |

## Production settings

`Jwt:SigningKey` must be provided by the environment (`Jwt__SigningKey`, at least 32 characters). The key in
`appsettings.Development.json` is for development only. Use a database account with limited rights, not `sa`.

## Not done yet

Menu and photos, appointments, subscriptions, admin endpoints, e-mail confirmation, password reset.

## Database

This version has its own database: `NeNerede2` (setting `Database:Name` in `src/NeNerede.Api/appsettings.json`).
The secret connection string only needs server, user and password. A `Database=` part in it is replaced by the setting.
The database is created on the first run when it is missing. There is no delete or reset feature: to start over, drop the database in SSMS by hand and run again.
To try another name without editing files, set the environment variable `Database__Name`.
