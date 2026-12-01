# backend1 – Proje Rehberi (senin okuman için)

Bu belge, backend1'in içinde ne olduğunu, hangi dosyanın ne işe yaradığını ve bir isteğin kodda nereden nereye gittiğini anlatır. Kodu açmadan önce burayı oku, sonra kodda gez.

Başka belgeler: `SURUM-NOTU.md` (bu sürümde ne değişti), `YENIDEN-KURULUM.md` (projeyi sıfırdan kurdurmak için yapay zekâya verilen belge), `README.md` (çalıştırma komutları).

---

## 1. Proje ne yapıyor?

Küçük esnaf için bir sistemin **sunucu kısmı** (Web API). Mobil uygulama ve web sitesi bu API'ye istek atar, API veritabanıyla (SQL Server) konuşur ve JSON döner.

Bu sürümde API şunları yapabiliyor:

- İl, ilçe, kategori listesi verir.
- Yayındaki dükkanları ilçeye ve kategoriye göre listeler.
- Kayıt olma, giriş yapma, oturumu yenileme, çıkış yapma.
- "Ben kimim?" sorusuna cevap verir (giriş gerektirir).

Henüz yok: esnafın dükkan eklemesi/düzenlemesi, menü, randevu, abonelik.

---

## 2. Klasör yapısı

```
backend1/
├─ NeNerede.slnx                 Çözüm dosyası: 5 projeyi bir arada tutar
├─ Directory.Build.props         Tüm projeler için ortak ayar (net10.0, Nullable açık)
├─ Directory.Packages.props      Tüm NuGet paket SÜRÜMLERİ tek yerde
├─ dotnet-tools.json             Yerel araç: dotnet-ef (migration komutları)
├─ scripts/smoke-test.ps1        Çalışan API'yi gerçek HTTP ile deneyen betik
├─ SURUM-NOTU.md, README.md, YENIDEN-KURULUM.md, PROJE-REHBERI.md
│
├─ src/
│  ├─ NeNerede.Domain/           İŞ KAVRAMLARI. Hiçbir pakete bağlı değil.
│  │   ├─ Common/                BaseEntity, IAggregateRoot, Slug
│  │   ├─ Locations/             City, District
│  │   ├─ Categories/            Category
│  │   ├─ Shops/                 Shop, ShopStatus
│  │   └─ Users/                 Roles (Customer / Owner / Admin)
│  │
│  ├─ NeNerede.Application/      UYGULAMA MANTIĞI + ARAYÜZLER. Veritabanını bilmez.
│  │   ├─ Abstractions/          IRepository<T>, IReadRepository<T>
│  │   ├─ Common/                Result<T>, Error, ErrorKind, PagedResponse<T>
│  │   ├─ Locations/             LocationService + Specifications/ (il, ilçe sorguları)
│  │   ├─ Categories/            CategoryService (+ sorgu sınıfı)
│  │   ├─ Shops/                 ShopService + Specifications/ (dükkan sorguları)
│  │   ├─ Auth/                  IAuthService, istek/cevap kayıtları (AuthModels)
│  │   └─ DependencyInjection.cs servisleri sisteme tanıtır
│  │
│  ├─ NeNerede.Infrastructure/   DIŞ DÜNYA: SQL Server, EF Core, Identity, JWT
│  │   ├─ Persistence/           AppDbContext, EfRepository, DatabaseInitializer,
│  │   │   ├─ Configurations/    tablo kuralları (uzunluk, indeks, ilişki)
│  │   │   ├─ Migrations/        veritabanı sürüm geçmişi (InitialCreate, AddIdentity)
│  │   │   └─ Seed/              cities.json + DatabaseSeeder (başlangıç verisi)
│  │   ├─ Identity/              ApplicationUser, RefreshToken, JwtOptions,
│  │   │                         TokenService, AuthService, IdentitySetup
│  │   └─ DependencyInjection.cs veritabanı + kimlik servislerini tanıtır
│  │
│  └─ NeNerede.Api/              GİRİŞ KAPISI: HTTP uçları
│      ├─ Controllers/           Cities, Categories, Shops, Auth, Me
│      ├─ Common/                ResultExtensions (hata → HTTP cevabı)
│      ├─ Program.cs             uygulamanın başlangıç ve ayar dosyası
│      └─ appsettings*.json      ayarlar (JWT, hız sınırı)
│
└─ tests/NeNerede.UnitTests/     37 test (xUnit)
    ├─ SlugTests, ShopSpecificationTests, ShopServiceTests   (backend0'dan)
    └─ Auth/ AuthHarness, RegistrationAndLoginTests, RefreshTokenTests
```

---

## 3. Katmanlar ve bağımlılıklar

Ok "bunu kullanır / bunu bilir" demek.

```
              Api ───────────────┐
               │                 │
               ▼                 ▼
         Application ◄──── Infrastructure
               │                 │
               ▼                 │
            Domain ◄─────────────┘
```

| Proje | Bildiği projeler | Neden |
|---|---|---|
| Domain | hiçbiri | İş kavramları saf kalır. Veritabanı, web, paket bilmez |
| Application | Domain | "Ne yapılacak"ı yazar. Veriye ihtiyaç duyunca **arayüz** tanımlar (IRepository, IAuthService) |
| Infrastructure | Application, Domain | O arayüzleri **gerçekleştirir** (EF Core, Identity). Veritabanı değişirse sadece burası değişir |
| Api | Application, Infrastructure | İsteği alır, servise verir. Başlangıçta her şeyi birbirine bağlar |

**Kural:** ok hep içeriye (Domain'e) doğru. Domain hiçbir şeye bağımlı olmasın.

İstek akışı ile proje referansı yönü aynı değildir: istek Api → Application → (arayüz) → Infrastructure → SQL Server yolunu izler, ama Application, Infrastructure'ı hiç tanımaz. Bağlantıyı çalışma anında "bağımlılık enjeksiyonu" (DI) kurar.

> **DI nedir?** Bir sınıf ihtiyacı olan nesneyi kendi yaratmaz, yapıcı metodunda ister. `Program.cs` hangi arayüze hangi sınıfın verileceğini kaydeder. Örnek: `ShopService`, `IReadRepository<Shop>` ister; sisteme `EfRepository<Shop>` verilir. Testte yerine sahte nesne verilebilir.

---

## 4. NuGet paketleri

Sürümler yalnızca `Directory.Packages.props` içinde yazılır (merkezi yönetim). Proje dosyalarında sürüm numarası yoktur.

| Paket | Sürüm | Hangi projede | Ne işe yarıyor |
|---|---|---|---|
| Ardalis.Specification | 10.0.0 | Application | Sorguları `Specification` sınıfı olarak yazma altyapısı |
| Ardalis.Specification.EntityFrameworkCore | 10.0.0 | Infrastructure | Specification'ı EF Core'da çalıştırır (`RepositoryBase`) |
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.15 | Infrastructure | EF Core'un SQL Server sürücüsü |
| Microsoft.EntityFrameworkCore.Design | 10.0.15 | Api, Infrastructure | Migration üretme araçları (yalnızca geliştirmede) |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 10.0.15 | Infrastructure | Kullanıcı, rol, şifre yönetimi + tabloları |
| Microsoft.AspNetCore.Authentication.JwtBearer | 10.0.15 | Api | Gelen `Authorization: Bearer` token'ını doğrular |
| Microsoft.IdentityModel.JsonWebTokens | 8.23.0 | Infrastructure | JWT üretmek için `JsonWebTokenHandler` |
| Microsoft.Extensions.Options.ConfigurationExtensions | 10.0.15 | Infrastructure | Ayar dosyasını `JwtOptions` sınıfına bağlar |
| Microsoft.Extensions.Options.DataAnnotations | 10.0.15 | Infrastructure | Ayarları `[Required]` ile doğrular (`ValidateOnStart`) |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.15 | Application | `AddScoped` gibi DI metotları |
| Microsoft.AspNetCore.OpenApi | 10.0.15 | Api | API'nin makine okunur açıklaması (OpenAPI) |
| Scalar.AspNetCore | 3.4.0 | Api | Tarayıcıda API deneme sayfası (`/scalar/v1`) |
| Microsoft.NET.Test.Sdk | 18.12.0 | Test | Test çalıştırıcısı |
| xunit / xunit.runner.visualstudio | 2.9.3 / 4.0.1 | Test | Test çerçevesi |
| NSubstitute | 6.2.0 | Test | Sahte (mock) nesne üretir |
| Microsoft.EntityFrameworkCore.InMemory | 10.0.15 | Test | Bellekte sahte veritabanı |
| Microsoft.Extensions.Configuration | 10.0.15 | Test | Test içinde ayar nesnesi kurmak için |

Araç: `dotnet-ef 10.0.15` (`dotnet-tools.json` içinde, yerel kurulum).

---

## 5. Veritabanı tabloları

SQL Server, veritabanı adı `NeNerede`. EF Core code-first: tablolar C# sınıflarından üretilir.

| Tablo | Sınıf | Önemli sütunlar / kurallar |
|---|---|---|
| Cities | City | Name (benzersiz), PlateCode (benzersiz, 1–81) |
| Districts | District | Name, CityId → Cities (silinince ilçeler de silinir). (CityId, Name) benzersiz |
| Categories | Category | Name, Slug (benzersiz), IsActive |
| Shops | Shop | Name, Slug (benzersiz), Address, Phone, WhatsAppNumber, Status (yazı olarak), IsDeleted, CategoryId/CityId/DistrictId (silme kısıtlı), OwnerId → AspNetUsers (boş olabilir) |
| AspNetUsers | ApplicationUser | Identity'nin kullanıcı tablosu + FullName, CreatedAt |
| AspNetRoles, AspNetUserRoles, AspNetUserClaims, AspNetRoleClaims, AspNetUserLogins, AspNetUserTokens | Identity | Identity'nin standart tabloları |
| RefreshTokens | RefreshToken | TokenHash (benzersiz, 64 hane), UserId → AspNetUsers, ExpiresAt, RevokedAt, ReplacedByTokenHash |
| __EFMigrationsHistory | EF | Hangi migration'ların uygulandığını tutar |

`Shops` üzerinde otomatik süzgeç var: `IsDeleted = true` olanlar hiçbir sorguda görünmez (`HasQueryFilter`).

---

## 6. Bir isteğin yolculuğu

### 6.1 `GET /api/v1/shops?districtId=5&categoryId=2` (dükkan listesi)

```
HTTP isteği
 └─ Program.cs                       yönlendirme (MapControllers)
     └─ ShopsController.List         districtId zorunlu, sayıları alır
         └─ ShopService.ListByDistrictAsync     (Application)
             │  page/pageSize sınırlanır (en az 1, en çok 50)
             ├─ shops.CountAsync(new PublishedShopsInDistrictSpec(...))
             └─ shops.ListAsync(new PublishedShopsInDistrictPageSpec(...))
                  │   "shops" = IReadRepository<Shop> arayüzü
                  ▼
                EfRepository<Shop>   (Infrastructure; Ardalis'in RepositoryBase'i)
                  ▼
                AppDbContext → EF Core → SQL Server (SELECT ... WHERE ... OFFSET/FETCH)
                  ▼
 ◄── PagedResponse<ShopSummaryResponse> ── JSON
```

Sorgunun kendisi (`Where Published, DistrictId, CategoryId`, sıralama, sayfalama, hangi alanların seçileceği) `PublishedShopsInDistrictPageSpec` sınıfında yazılıdır. Say­mak için olan `PublishedShopsInDistrictSpec` ile aynı süzgeç `ShopFilters.PublishedInDistrict` içinde tek yerde durur.

### 6.2 `POST /api/v1/auth/register` (kayıt)

```
AuthController.Register                          [EnableRateLimiting("auth")]: IP başına dakikada 20
 └─ IAuthService.RegisterAsync                   (Application'daki arayüz)
     └─ AuthService.RegisterAsync                (Infrastructure)
         1. Rol "Customer" veya "Owner" mu? Değilse Error("invalid_role")
         2. UserManager.CreateAsync(user, şifre)  → şifre kuralları + tekrar eden e-posta kontrolü
         3. UserManager.AddToRoleAsync(user, rol)
         4. IssueTokensAsync:
              TokenService.CreateAccessToken      → JWT (15 dk)
              TokenService.CreateRefreshToken     → rastgele metin + SHA-256 özeti
              RefreshTokens tablosuna ÖZET kaydedilir (asıl metin saklanmaz)
         ▼
 Result<AuthResponse>  (başarılı ya da Error)
 └─ Controller: başarılıysa 201 + JSON, hata ise ResultExtensions.ToProblem → 400/409 + "code"
```

### 6.3 `POST /api/v1/auth/login`

`AuthService.LoginAsync`: e-postayla kullanıcıyı bul → kilitli mi? → şifre doğru mu? Yanlışsa sayaç artar (5 yanlışta 5 dk kilit), "kullanıcı yok" ile "şifre yanlış" **aynı** `invalid_credentials` cevabını alır. Doğruysa sayaç sıfırlanır ve token'lar verilir.

### 6.4 `POST /api/v1/auth/refresh` (oturum yenileme)

`AuthService.RefreshAsync`:

1. Gelen metnin özeti alınır, tabloda aranır. Yoksa `invalid_refresh_token`.
2. Kayıt **daha önce kullanılmışsa** (`RevokedAt` dolu): biri eski token'ı tekrar deniyor demektir. O kullanıcının **tüm** açık refresh token'ları iptal edilir. Cevap `invalid_refresh_token`.
3. Süresi dolmuşsa hata.
4. Kullanıcı yoksa veya kilitliyse hepsi iptal, hata.
5. Hepsi tamamsa eski kayıt iptal edilir (`RevokedAt`, `ReplacedByTokenHash`), yeni çift üretilir.

### 6.5 `GET /api/v1/me` (giriş gerekli)

```
İstek: Authorization: Bearer <access token>
 └─ UseAuthentication (Program.cs)    JwtBearer: imza, issuer, audience, süre kontrolü
     └─ UseAuthorization              [Authorize] var mı? token geçerli mi? yoksa 401
         └─ MeController.Get          token içindeki "sub" (kullanıcı kimliği) okunur
             └─ AuthService.GetUserAsync → UserResponse
```

### 6.6 Uygulama açılırken (Program.cs sırası)

1. `AddApplication()` → servisler kaydedilir.
2. `AddInfrastructure(config)` → bağlantı dizesi okunur (yoksa açık hata), `AppDbContext`, repository'ler ve kimlik servisleri kaydedilir. JWT ayarları geçersizse (anahtar 32 karakterden kısa gibi) uygulama **hiç başlamaz** (`ValidateOnStart`).
3. JWT doğrulama, yetkilendirme, hız sınırı, CORS ayarlanır.
4. Geliştirme ortamındaysa: Scalar/OpenAPI açılır ve `DatabaseInitializer.InitializeAsync` çalışır:
   `MigrateAsync` (veritabanı yoksa **oluşturur**, tabloları kurar/günceller) → il/ilçe/kategori tohumu → rol ve isteğe bağlı admin tohumu → demo dükkanlar.
5. Ara katman sırası: hız sınırı → kimlik doğrulama → yetkilendirme → uçlar.

---

## 7. Dosya ve metot sözlüğü

### Domain

| Dosya | İçerik |
|---|---|
| `Common/BaseEntity.cs` | `BaseEntity` (Id), `IAggregateRoot` (boş işaret arayüzü: "bu varlık repository ile yüklenip kaydedilebilir") |
| `Common/Slug.cs` | `Slug.From(text)`: Türkçe karakterleri çevirir, harf/rakam dışını `-` yapar, "Ümraniye Berberi" → "umraniye-berberi" |
| `Locations/City.cs`, `District.cs` | İl (PlateCode, Districts), ilçe (CityId) |
| `Categories/Category.cs` | Name, Slug, IsActive; `Category.Create(name)` slug'ı kendisi üretir |
| `Shops/Shop.cs` | Dükkan alanları. `Publish()`, `Suspend()`, `SoftDelete()` durumu değiştirir. `Status` ve `IsDeleted` dışarıdan doğrudan atanamaz (private set), yalnızca bu metotlarla değişir |
| `Shops/ShopStatus.cs` | Draft, Published, Suspended |
| `Users/Roles.cs` | `Customer`, `Owner`, `Admin`; `SelfService` = kayıtta seçilebilenler (Admin yok) |

### Application

| Dosya | İçerik |
|---|---|
| `Abstractions/IRepository.cs` | `IRepository<T>` (okuma+yazma), `IReadRepository<T>` (yalnızca okuma). Sorgular metot olarak değil Specification olarak verilir |
| `Common/Result.cs` | `Result<T>`: `IsSuccess`, `Value`, `Error`. `Error(Code, Message, Kind)`. `ErrorKind`: Validation, Unauthorized, Forbidden, NotFound, Conflict, Locked. Beklenen hatalar istisna yerine buradan döner |
| `Common/PagedResponse.cs` | Items, Total, Page, PageSize |
| `Locations/LocationService.cs` | `ListCitiesAsync`, `ListDistrictsAsync` (il yoksa `null`) |
| `Locations/Specifications/` | `CitiesOrderedSpec` (plakaya göre), `DistrictsByCitySpec(cityId)` (ada göre) |
| `Categories/CategoryService.cs` | `ListAsync`; `ActiveCategoriesSpec` aktif kategorileri addan sıralı verir |
| `Shops/ShopService.cs` | `ListByDistrictAsync`: sayfa sınırlama, sayı + liste sorgusu |
| `Shops/Specifications/PublishedShopsInDistrictSpec.cs` | Sayma sorgusu, sayfa sorgusu ve ortak süzgeç `ShopFilters` |
| `Auth/AuthModels.cs` | `RegisterRequest`, `LoginRequest`, `RefreshRequest`, `LogoutRequest`, `UserResponse`, `AuthResponse`. Doğrulama kuralları yapıcı parametrelerinde |
| `Auth/IAuthService.cs` | `RegisterAsync`, `LoginAsync`, `RefreshAsync`, `LogoutAsync`, `GetUserAsync` |
| `DependencyInjection.cs` | `AddApplication()`: üç servisi kaydeder |

### Infrastructure

| Dosya | İçerik |
|---|---|
| `Persistence/AppDbContext.cs` | `IdentityDbContext<ApplicationUser>`'dan türer. DbSet: Cities, Districts, Categories, Shops, RefreshTokens. `OnModelCreating` önce Identity'yi, sonra `Configurations/` içindekileri uygular |
| `Persistence/EfRepository.cs` | Tek, genel repository. Her varlık için yeniden yazılmaz |
| `Persistence/Configurations/*` | Tablo kuralları (uzunluk, benzersiz indeks, silme davranışı) |
| `Persistence/DatabaseInitializer.cs` | `InitializeAsync`: migrate + tohumlar. Hata olursa anlaşılır log yazar |
| `Persistence/Seed/DatabaseSeeder.cs` | `SeedReferenceDataAsync` (81 il, ilçeler, 10 kategori), `SeedDemoShopsAsync` (3 sahte dükkan) |
| `Persistence/Seed/cities.json` | Gömülü kaynak. Alanlar: `il`, `plaka`, `ilceleri` |
| `Identity/ApplicationUser.cs` | `IdentityUser` + FullName, CreatedAt |
| `Identity/RefreshToken.cs` | Refresh token kaydı (yalnızca özet) |
| `Identity/JwtOptions.cs` | Ayar sınıfı + `ToValidationParameters()` (token doğrulama kuralları) |
| `Identity/TokenService.cs` | `CreateAccessToken`, `CreateRefreshToken`, `HashRefreshToken` |
| `Identity/AuthService.cs` | Kayıt, giriş, yenileme, çıkış, kullanıcı getirme (6. bölümdeki akışlar) |
| `Identity/IdentitySetup.cs` | `AddIdentityServices` (Identity ayarları: şifre kuralı, kilit) ve `SeedIdentityAsync` (roller, isteğe bağlı admin) |
| `DependencyInjection.cs` | `AddInfrastructure`: bağlantı, DbContext (`EnableRetryOnFailure`), repository, kimlik |

### Api

| Dosya | İçerik |
|---|---|
| `Program.cs` | Başlangıç. Servis kayıtları, JWT, hız sınırı, CORS, ara katmanlar, `/health` |
| `Controllers/CitiesController.cs` | `GET /api/v1/cities`, `GET /api/v1/cities/{cityId}/districts` |
| `Controllers/CategoriesController.cs` | `GET /api/v1/categories` |
| `Controllers/ShopsController.cs` | `GET /api/v1/shops` |
| `Controllers/AuthController.cs` | `register`, `login`, `refresh`, `logout` |
| `Controllers/MeController.cs` | `GET /api/v1/me` (`[Authorize]`) |
| `Common/ResultExtensions.cs` | `ToProblem(error)`: ErrorKind → HTTP durum kodu (400, 401, 403, 404, 409, 423) ve `code` alanı |

---

## 8. Kullanılan desenler (mülakatta anlatılabilir)

| Desen | Nerede | Kısaca |
|---|---|---|
| Katmanlı mimari | 4 proje | İş mantığı veritabanından ayrı |
| Repository + Specification | `IRepository`, `*Spec` sınıfları | Sorgu ayrı sınıf, tek genel repository. Test kolay |
| Bağımlılık enjeksiyonu | `DependencyInjection.cs` dosyaları | Sınıflar ihtiyacını dışarıdan ister |
| Result deseni | `Result<T>` | Beklenen hata istisna değil, değer olarak döner |
| Options deseni | `JwtOptions` | Ayar dosyası → tipli sınıf, başlangıçta doğrulama |
| DTO / Response kayıtları | `*Response`, `*Request` | Veritabanı sınıfını doğrudan dışarı vermeyiz |
| Soft delete | `Shop.IsDeleted` + query filter | Silinen kayıt gizlenir, yok edilmez |
| Refresh token rotasyonu | `AuthService` | Her yenilemede yeni token, eskisi iptal |

---

## 9. Çalıştırma ve kontrol

```powershell
cd C:\Users\Meyer\Desktop\MMCClaude\NeNerede\backend1
dotnet run --project src/NeNerede.Api --launch-profile http    # http://localhost:5100/scalar/v1
dotnet test NeNerede.slnx                                       # 37 test
.\scripts\smoke-test.ps1 -BaseUrl http://localhost:5100         # API çalışırken, 22 kontrol
```

Bağlantı bilgisi `user-secrets` içinde (bilgisayara bağlı, depoda yok). Yeni bilgisayarda bir kez:

```powershell
dotnet user-secrets set "ConnectionStrings:Default" "Server=...;User Id=...;Password=...;Encrypt=True;TrustServerCertificate=True" --project src/NeNerede.Api
```

## 10. Kısa sözlük

- **Slug**: Adresin okunur kısmı. "Demo Berber Ahmet" → `demo-berber-ahmet`.
- **JWT**: İmzalı küçük bir kimlik kartı. İçinde kullanıcı kimliği ve roller var, sunucu imzayı doğrulayarak kim olduğunu anlar.
- **Access token**: 15 dakikalık kimlik kartı. **Refresh token**: yenisini almak için 30 günlük tek kullanımlık bilet.
- **Migration**: Veritabanı şemasının sürüm geçmişi. Model değişince yeni migration üretilir.
- **Specification**: Bir sorgunun kendi sınıfında yazılmış hali ("yayındaki, bu ilçedeki dükkanlar").
- **Middleware (ara katman)**: İsteğin controller'a varmadan önce geçtiği adımlar (hız sınırı, kimlik, yetki).

## Veritabanı adı (sonradan eklendi)

Bu sürüm **NeNerede1** veritabanını kullanır. Ad `src/NeNerede.Api/appsettings.json` içindeki `Database:Name` ayarından gelir.
Akış: `Program.cs` → `AddInfrastructure` → gizli bağlantı dizesi okunur → `DatabaseName.Apply` veritabanı adını ayardakiyle değiştirir → `AddDbContext` bu dizeyi kullanır → açılışta `MigrateAsync` veritabanı yoksa oluşturur. Ayrıntılı anlatım: `docs/07-VERITABANI-NASIL-OLUSUR.md`.
