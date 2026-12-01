# backend0 – Proje Rehberi (senin okuman için)

backend0, projenin **iskeletidir**: katmanlar, veritabanı, il/ilçe/kategori/dükkan listesi. Kimlik yoktur. Bu klasör dondurulmuştur; gelişmiş hali `backend1`'dedir.

Ayrıntılı anlatım için `backend1/PROJE-REHBERI.md` dosyasına bak. Orada anlatılanların backend0'da **olmayan** kısmı aşağıdadır, geri kalanı aynıdır.

Diğer belgeler: `SURUM-NOTU.md`, `YENIDEN-KURULUM.md`, `README.md`.

---

## 1. Ne yapıyor?

- `GET /health`
- `GET /api/v1/cities`, `GET /api/v1/cities/{id}/districts`
- `GET /api/v1/categories`
- `GET /api/v1/shops?districtId=&categoryId=&page=&pageSize=` (`districtId` zorunlu)
- Geliştirmede açılışta veritabanını kendisi kurar, 81 il + ilçeler + 10 kategori + 3 sahte dükkan ekler.

Kayıt, giriş, rol, token yok. Kimse bir şeyi değiştiremez; yalnızca okuma uçları var.

## 2. Klasör yapısı

```
backend0/
├─ NeNerede.slnx, Directory.Build.props, Directory.Packages.props, dotnet-tools.json
├─ src/
│  ├─ NeNerede.Domain/          BaseEntity, IAggregateRoot, Slug, City, District, Category, Shop, ShopStatus
│  ├─ NeNerede.Application/     IRepository, PagedResponse, Location/Category/Shop servisleri + Specification'lar
│  ├─ NeNerede.Infrastructure/  AppDbContext, EfRepository, Configurations, Migrations(InitialCreate),
│  │                            Seed (cities.json, DatabaseSeeder), DatabaseInitializer, DependencyInjection
│  └─ NeNerede.Api/             Program.cs, 3 controller (Cities, Categories, Shops)
└─ tests/NeNerede.UnitTests/    19 test: SlugTests, ShopSpecificationTests, ShopServiceTests, DatabaseNameTests
```

backend1'de eklenenler (burada **yok**): `Domain/Users/Roles.cs`, `Application/Auth/`, `Application/Common/Result.cs`, `Infrastructure/Identity/`, `Configurations/IdentityConfigurations.cs`, `AddIdentity` migration'ı, `AuthController`, `MeController`, `ResultExtensions`, `appsettings.Development.json`, `scripts/smoke-test.ps1`, `tests/.../Auth/`.

## 3. Katmanlar

Aynı şema: Api → Application ← Infrastructure, ikisi de Domain'e bakar. Domain hiçbir şeye bağlı değil.

## 4. NuGet paketleri

| Paket | Sürüm | Proje |
|---|---|---|
| Ardalis.Specification | 10.0.0 | Application |
| Ardalis.Specification.EntityFrameworkCore | 10.0.0 | Infrastructure |
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.15 | Infrastructure |
| Microsoft.EntityFrameworkCore.Design | 10.0.15 | Api, Infrastructure (yalnız geliştirme) |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.15 | Application |
| Microsoft.AspNetCore.OpenApi | 10.0.15 | Api |
| Scalar.AspNetCore | 3.4.0 | Api |
| Microsoft.NET.Test.Sdk, xunit, xunit.runner.visualstudio, NSubstitute | 18.12.0, 2.9.3, 4.0.1, 6.2.0 | Test |

Identity, JWT ve InMemory paketleri bu sürümde yok.

## 5. Veritabanı

Tablolar: `Cities`, `Districts`, `Categories`, `Shops`, `__EFMigrationsHistory` (5 tane). `Shops.OwnerId` düz bir metin sütunudur, henüz hiçbir tabloya bağlı değildir (backend1'de kullanıcı tablosuna bağlandı).

## 6. Dükkan listesi isteğinin yolu

```
GET /api/v1/shops?districtId=5&categoryId=2
 └─ ShopsController.List
     └─ ShopService.ListByDistrictAsync            (sayfa sınırı: varsayılan 20, en çok 50)
         ├─ CountAsync(PublishedShopsInDistrictSpec)
         └─ ListAsync(PublishedShopsInDistrictPageSpec)
              └─ IReadRepository<Shop> → EfRepository<Shop> → AppDbContext → SQL Server
 ◄── PagedResponse<ShopSummaryResponse>
```

İl, ilçe ve kategori uçları aynı yolu izler: Controller → Service → Specification → Repository → veritabanı.

## 7. Başlangıç sırası (Program.cs)

`AddApplication` → `AddInfrastructure` (bağlantı dizesi yoksa açık hata) → controller, ProblemDetails, OpenAPI, CORS → geliştirmede Scalar ve `DatabaseInitializer` (veritabanı yoksa oluştur, migrate, tohum) → `/health` → controller'lar.

## 8. Dosya sözlüğü (kısa)

Dosyaların işlevi `backend1/PROJE-REHBERI.md` bölüm 7'deki tabloyla aynıdır. Farklı olanlar:

| Dosya | backend0'daki hali |
|---|---|
| `AppDbContext` | Düz `DbContext` (Identity yok), DbSet: Cities, Districts, Categories, Shops |
| `DatabaseInitializer` | Migrate + `SeedReferenceDataAsync` + (geliştirmede) `SeedDemoShopsAsync`; rol/admin tohumu yok |
| `Infrastructure/DependencyInjection` | Yalnız veritabanı + repository, kimlik kaydı yok |
| `ShopConfiguration` | `OwnerId` için ilişki tanımı yok |
| `Program.cs` | Kimlik doğrulama, yetkilendirme, hız sınırı yok |
| `appsettings.json` | Yalnız Logging ve AllowedHosts |

## 9. Çalıştırma

```powershell
cd C:\Users\Meyer\Desktop\MMCClaude\NeNerede\backend0
dotnet run --project src/NeNerede.Api --launch-profile http   # http://localhost:5100/scalar/v1
dotnet test NeNerede.slnx                                      # 19 test
```

Not: backend0 kendi veritabanını (**NeNerede0**) kullanır. Ad `src/NeNerede.Api/appsettings.json` içindeki `Database:Name` ayarından gelir, diğer sürümlerin veritabanlarıyla karışmaz. Veritabanı yoksa ilk çalıştırmada oluşturulur.

## Veritabanı adı (sonradan eklendi)

Bu sürüm **NeNerede0** veritabanını kullanır. Ad `src/NeNerede.Api/appsettings.json` içindeki `Database:Name` ayarından gelir.
Akış: `Program.cs` → `AddInfrastructure` → gizli bağlantı dizesi okunur → `DatabaseName.Apply` veritabanı adını ayardakiyle değiştirir → `AddDbContext` bu dizeyi kullanır → açılışta `MigrateAsync` veritabanı yoksa oluşturur. Ayrıntılı anlatım: `docs/07-VERITABANI-NASIL-OLUSUR.md`.
