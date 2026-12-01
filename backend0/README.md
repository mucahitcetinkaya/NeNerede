# NeNerede backend

.NET 10 Web API. Layers: `Domain`, `Application`, `Infrastructure`, `Api` (see `../docs/02-MIMARI.md`).
Data access uses `IRepository<T>` + Specification (see `../docs/adr/004-repository-specification.md`).

## Run

```powershell
# one time: store the connection string on this machine (never commit it)
dotnet user-secrets set "ConnectionStrings:Default" "Server=<server>;User Id=<user>;Password=<password>;Encrypt=True;TrustServerCertificate=True" --project src/NeNerede.Api

dotnet tool restore
dotnet run --project src/NeNerede.Api --launch-profile http
```

In Development the app applies migrations and seeds provinces, districts, categories and three demo shops on startup.
API reference (Scalar): `http://localhost:5100/scalar/v1`

## Useful commands

```powershell
dotnet test NeNerede.slnx

# add a migration, then restart the API (it applies pending migrations in Development)
dotnet tool run dotnet-ef migrations add <Name> -p src/NeNerede.Infrastructure -s src/NeNerede.Api -o Persistence/Migrations
```

## Endpoints (v1)

| Method | Path | Notes |
|---|---|---|
| GET | `/health` | |
| GET | `/api/v1/cities` | 81 provinces |
| GET | `/api/v1/cities/{cityId}/districts` | 404 when the city does not exist |
| GET | `/api/v1/categories` | active categories |
| GET | `/api/v1/shops?districtId=&categoryId=&page=&pageSize=` | `districtId` required |

## Not done yet

Identity and JWT, shop owner endpoints (create and edit shop, menu), appointments, subscriptions.

## Database

This version has its own database: `NeNerede0` (setting `Database:Name` in `src/NeNerede.Api/appsettings.json`).
The secret connection string only needs server, user and password. A `Database=` part in it is replaced by the setting.
The database is created on the first run when it is missing. There is no delete or reset feature: to start over, drop the database in SSMS by hand and run again.
To try another name without editing files, set the environment variable `Database__Name`.
