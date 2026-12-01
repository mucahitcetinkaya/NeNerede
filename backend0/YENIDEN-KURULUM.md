# backend0 – Yeniden Kurulum Belgesi (yapay zekâ için)

**Amaç:** `backend0` klasörünü sıfırdan yeniden üretmek.
**Doğruluk kaynağı:** Klasör duruyorsa kod orada. Çelişki olursa kod geçerlidir, belgeyi düzelt. Dondurulmuş klasöre yazma, yeni klasöre kur.

backend0, `backend1`'in **alt kümesidir**. Tam ayrıntı (paket sürümleri, kök dosyalar, her sınıfın davranışı, tuzaklar) için `..\backend1\YENIDEN-KURULUM.md` dosyasını oku ve aşağıdaki **farkları** uygula. Bu dosya yalnızca farkları ve backend0'a özgü bilgiyi içerir.

---

## 1. Kapsam

Katmanlar (Domain, Application, Infrastructure, Api, UnitTests), SQL Server + EF Core code-first, Repository + Specification (Ardalis.Specification 10.0.0), il/ilçe/kategori/dükkan listesi uçları, açılışta otomatik veritabanı kurulumu. **Kimlik yok.**

## 2. backend1 belgesine göre farklar

### Kök dosyalar
- `Directory.Build.props`, `dotnet-tools.json`, `NeNerede.slnx`, `.gitignore`: backend1 ile aynı.
- `Directory.Packages.props`: yalnızca şu paketler: Ardalis.Specification 10.0.0, Ardalis.Specification.EntityFrameworkCore 10.0.0, Microsoft.AspNetCore.OpenApi 10.0.15, Microsoft.EntityFrameworkCore.Design 10.0.15, Microsoft.EntityFrameworkCore.SqlServer 10.0.15, Microsoft.Extensions.DependencyInjection.Abstractions 10.0.15, Microsoft.NET.Test.Sdk 18.12.0, NSubstitute 6.2.0, Scalar.AspNetCore 3.4.0, xunit 2.9.3, xunit.runner.visualstudio 4.0.1. (Identity, JwtBearer, JsonWebTokens, Options.*, InMemory, Configuration paketleri **yok**.)
- `scripts/` klasörü yok.

### Projeler
- Domain: backend1 ile aynı, **`Users/Roles.cs` yok**. `Shop.OwnerId` düz `string?`.
- Application: `Auth/` klasörü ve `Common/Result.cs` **yok**. Diğer her şey aynı (`Abstractions`, `Common/PagedResponse.cs`, Locations, Categories, Shops, `DependencyInjection.cs`).
- Infrastructure: csproj'da yalnızca `Ardalis.Specification.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Design` (PrivateAssets all), `Microsoft.EntityFrameworkCore.SqlServer` ve gömülü `cities.json`. `Identity/` klasörü, `IdentityConfigurations.cs` **yok**.
  - `AppDbContext : DbContext` (Identity değil), DbSet: Cities, Districts, Categories, Shops. `OnModelCreating` yalnızca `ApplyConfigurationsFromAssembly`.
  - `DatabaseInitializer`: `MigrateAsync` → `SeedReferenceDataAsync` → (`includeDemoData` ise) `SeedDemoShopsAsync`. Kimlik tohumu yok.
  - `DependencyInjection.AddInfrastructure`: bağlantı dizesi + `AddDbContext` (`EnableRetryOnFailure`) + iki açık-generic repository kaydı. `AddIdentityServices` çağrısı yok.
  - `ShopConfiguration`: `HasOne<ApplicationUser>()` ilişkisi **yok**; geri kalan aynı (query filter, indeksler, Restrict).
  - Migration'lar: yalnızca `20261130143501_InitialCreate` (+ Designer, `AppDbContextModelSnapshot`). Klasörü dondurulmuş backend0'dan birebir kopyala.
  - `Seed/` aynı (DatabaseSeeder, cities.json).
- Api: csproj paketleri `Microsoft.AspNetCore.OpenApi`, `Microsoft.EntityFrameworkCore.Design`, `Scalar.AspNetCore`; **JwtBearer yok**. Controller'lar yalnızca Cities, Categories, Shops. `Common/ResultExtensions.cs`, `AuthController`, `MeController`, `appsettings.Development.json` **yok**.
  - `appsettings.json`: yalnızca Logging (aynı seviyeler) ve `AllowedHosts: "*"`.
  - `launchSettings.json`: backend1 ile aynı (http, 5100, `scalar/v1`).
  - `Program.cs`:
    ```csharp
    var builder = WebApplication.CreateBuilder(args);
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddControllers();
    builder.Services.AddProblemDetails();
    builder.Services.AddOpenApi();
    builder.Services.AddCors(o => o.AddPolicy("Development", p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
    var app = builder.Build();
    if (app.Environment.IsDevelopment())
    {
        app.UseCors("Development"); app.MapOpenApi(); app.MapScalarApiReference();
        await DatabaseInitializer.InitializeAsync(app.Services, includeDemoData: true);
    }
    else { app.UseExceptionHandler(); app.UseHsts(); app.UseHttpsRedirection(); }
    app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
    app.MapControllers();
    app.Run();
    public partial class Program;
    ```
- UnitTests: csproj ProjectReference Application, Domain ve Infrastructure (Infrastructure, `DatabaseNameTests` için sonradan eklendi); paketler Microsoft.NET.Test.Sdk, NSubstitute, xunit, xunit.runner.visualstudio. Testler: `SlugTests`, `ShopSpecificationTests`, `ShopServiceTests`, `Usings.cs` (`global using Xunit;`). **19 test** (13 + 6 `DatabaseNameTests`), `Auth/` klasörü yok.

### `ShopsController`
`[FromQuery, BindRequired, Range(1, int.MaxValue)] int districtId` backend0'ın **son** halinde de vardır (districtId'siz istek 400). `ProblemDetails` için `AddProblemDetails()` açık.

## 3. Doğrulama

```powershell
dotnet build NeNerede.slnx
dotnet test NeNerede.slnx            # beklenen: 19 geçti
dotnet run --project src/NeNerede.Api --launch-profile http
# GET /health -> 200; /api/v1/cities -> 81 kayıt; /api/v1/shops?districtId=<Ümraniye id> -> 3 dükkan
```

Bağlantı dizesi user-secrets'ta (`UserSecretsId e42db098-74a5-40db-b1f9-825502152562`, `ConnectionStrings:Default`).

## 4. Veritabanı uyarısı

backend0 `NeNerede0` veritabanını kullanır (`appsettings.json` → `Database:Name`). Şema 5 tablodur (`Cities`, `Districts`, `Categories`, `Shops`, `__EFMigrationsHistory`). Geçici bir veritabanı gerekirse ortam değişkeni `Database__Name` ile ad ver ve işin bitince `sqlcmd` ile sil.

## Sonradan eklenen (01.12.2026): sürüm başına veritabanı

Bu sürüm `NeNerede0` veritabanını kullanır. Yeniden kurulumda şunlar **ayrıca** yapılır:

1. `src/NeNerede.Infrastructure/Persistence/DatabaseName.cs` (yeni):

```csharp
using Microsoft.Data.SqlClient;

namespace NeNerede.Infrastructure.Persistence;

public static class DatabaseName
{
    public const string SettingName = "Database:Name";

    public static string Apply(string connectionString, string? databaseName)
    {
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            return connectionString;
        }

        // The builder escapes the value, so a name cannot smuggle in other connection settings.
        var builder = new SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = databaseName.Trim()
        };
        return builder.ConnectionString;
    }
}
```

2. `src/NeNerede.Infrastructure/DependencyInjection.cs`: bağlantı dizesi okunduktan sonra, `AddDbContext` satırından **önce**:
   `connectionString = DatabaseName.Apply(connectionString, configuration[DatabaseName.SettingName]);`
3. `src/NeNerede.Api/appsettings.json`: `"Database": { "Name": "NeNerede0" }`.
4. `DatabaseInitializer`: son log satırı `logger.LogInformation("Database {DatabaseName} is ready.", db.Database.GetDbConnection().Database);`.
5. Gizli bağlantı dizesi artık `Database=` içermek zorunda değil (içeriyorsa ayar onu ezer).
6. `tests/NeNerede.UnitTests/DatabaseNameTests.cs` (yeni, 6 test): ayarlanan ad bağlantı dizesindeki adın yerine geçer (sunucu, kullanıcı ve şifre korunur); `Database=` olmayan dizeye ad eklenir; ad `null`, boş ya da boşluksa dize aynen döner (3 InlineData); `"Evil;Password=stolen"` gibi bir ad başka bağlantı ayarı ekleyemez (tamamı veritabanı adı olur, şifre değişmez). `SqlConnectionStringBuilder` ile ayrıştırılarak doğrulanır.
7. backend0 test projesine `Infrastructure` ProjectReference'ı eklenir.
Beklenen toplam test sayısı: **19**.

Silme veya sıfırlama özelliği **eklenmedi**; veritabanı elle silinir.
