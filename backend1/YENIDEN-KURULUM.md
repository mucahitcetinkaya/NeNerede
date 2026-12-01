# backend1 – Yeniden Kurulum Belgesi (yapay zekâ için)

**Amaç:** Bu belgeyi okuyan bir yapay zekâ, `backend1` klasörünü sıfırdan, aynı davranışla yeniden oluşturabilmeli.
**Doğruluk kaynağı:** Klasör duruyorsa kod orada. Bu belge onun yeniden üretim tarifidir. Belge ile kod çelişirse kod geçerlidir, çelişkiyi belgeye düzelt.
**Kural:** Bu klasör dondurulmuştur. Yeniden kuruyorsan **yeni** bir klasöre kur (örn. `backend1-rebuild`), eskisine dokunma.

---

## 0. Ön koşullar

- .NET SDK 10 veya üstü (geliştirme makinesinde 11.0.100 var, hedef `net10.0`). `dotnet --version` ile bak.
- SQL Server (geliştirme: `DESKTOP-SHOA45I`, SQL Server Authentication). Bağlantı bilgisini **user-secrets**'a koy, dosyaya yazma.
- `UserSecretsId` = `e42db098-74a5-40db-b1f9-825502152562` (tüm sürüm klasörlerinde aynı; bu yüzden bağlantı bilgisi tekrar girilmez).
- Git kurulu değil. Çözüm dosyası biçimi `.slnx` ve **elle yazılır** (`dotnet sln add` bu ortamda hata verdi).
- Windows PowerShell 5.1. `&&` yok. Komutları `;` ile bağla.

## 1. Mimari kararlar (değiştirme)

1. Katmanlar: Domain ← Application ← Infrastructure; Api, Application + Infrastructure'a bağlı. Domain hiçbir pakete bağlı değil.
2. Veri erişimi: Repository + Specification (Ardalis.Specification 10.0.0). Servisler `IReadRepository<T>` ister, tek genel `EfRepository<T>` vardır. Sorgular `Specification<T>` / `Specification<T,TResult>` sınıfıdır. (ADR-004)
3. Veritabanı SQL Server, EF Core code-first. (ADR-001)
4. Kimlik: ASP.NET Core Identity + kendi JWT'miz + dönen refresh token. (ADR-005)
5. Beklenen hatalar `Result<T>` ile döner, istisna fırlatılmaz. Her hatanın sabit bir `Code` değeri vardır.
6. Doğrulama öznitelikleri record'ların **yapıcı parametrelerine** yazılır. `[property: Required]` kullanma: ASP.NET Core çalışma anında 500 verir, birim testler bunu yakalamaz.
7. Kod adları İngilizce; kullanıcıya dönen hata mesajları Türkçe. Sınıf ve metotların üstündeki `///` açıklamaları öğrenme amacıyla **Türkçe** yazılmıştır (sonradan eklendi, davranış değiştirmez). Yeniden kurarken kod klasörden kopyalanıyorsa açıklamalar da gelir; sıfırdan yazılıyorsa her sınıf ve metot için ne yapar, neden var, kim çağırır bilgisi Türkçe yazılmalıdır.

## 2. Kök dosyalar

`Directory.Build.props`
```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <LangVersion>latest</LangVersion>
    <TreatWarningsAsErrors>false</TreatWarningsAsErrors>
  </PropertyGroup>
</Project>
```

`Directory.Packages.props` (merkezi sürüm yönetimi; csproj'larda `Version` yazılmaz)
```xml
<Project>
  <PropertyGroup><ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally></PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="Ardalis.Specification" Version="10.0.0" />
    <PackageVersion Include="Ardalis.Specification.EntityFrameworkCore" Version="10.0.0" />
    <PackageVersion Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="10.0.15" />
    <PackageVersion Include="Microsoft.AspNetCore.Identity.EntityFrameworkCore" Version="10.0.15" />
    <PackageVersion Include="Microsoft.AspNetCore.OpenApi" Version="10.0.15" />
    <PackageVersion Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.15" />
    <PackageVersion Include="Microsoft.EntityFrameworkCore.InMemory" Version="10.0.15" />
    <PackageVersion Include="Microsoft.EntityFrameworkCore.SqlServer" Version="10.0.15" />
    <PackageVersion Include="Microsoft.Extensions.Configuration" Version="10.0.15" />
    <PackageVersion Include="Microsoft.Extensions.DependencyInjection.Abstractions" Version="10.0.15" />
    <PackageVersion Include="Microsoft.Extensions.Options.ConfigurationExtensions" Version="10.0.15" />
    <PackageVersion Include="Microsoft.Extensions.Options.DataAnnotations" Version="10.0.15" />
    <PackageVersion Include="Microsoft.IdentityModel.JsonWebTokens" Version="8.23.0" />
    <PackageVersion Include="Microsoft.NET.Test.Sdk" Version="18.12.0" />
    <PackageVersion Include="NSubstitute" Version="6.2.0" />
    <PackageVersion Include="Scalar.AspNetCore" Version="3.4.0" />
    <PackageVersion Include="xunit" Version="2.9.3" />
    <PackageVersion Include="xunit.runner.visualstudio" Version="4.0.1" />
  </ItemGroup>
</Project>
```
Sürümleri **sabit** yaz (`10.*` gibi kayan sürüm yazma; bir kez sorun çıkardı).

`dotnet-tools.json`: `dotnet-ef` sürüm `10.0.15`, komut `dotnet-ef`, `rollForward: false`. Kurulum: `dotnet new tool-manifest; dotnet tool install dotnet-ef --version 10.0.15`.

`NeNerede.slnx`
```xml
<Solution>
  <Folder Name="/src/">
    <Project Path="src/NeNerede.Domain/NeNerede.Domain.csproj" />
    <Project Path="src/NeNerede.Application/NeNerede.Application.csproj" />
    <Project Path="src/NeNerede.Infrastructure/NeNerede.Infrastructure.csproj" />
    <Project Path="src/NeNerede.Api/NeNerede.Api.csproj" />
  </Folder>
  <Folder Name="/tests/">
    <Project Path="tests/NeNerede.UnitTests/NeNerede.UnitTests.csproj" />
  </Folder>
</Solution>
```

`.gitignore`: `bin/`, `obj/`, `.vs/`, `*.user`, `*.suo`, `appsettings.*.local.json`.

## 3. Proje dosyaları (csproj)

| Proje | SDK | ProjectReference | PackageReference |
|---|---|---|---|
| Domain | Microsoft.NET.Sdk | yok | yok (dosya boş `<Project Sdk="Microsoft.NET.Sdk"></Project>`) |
| Application | Microsoft.NET.Sdk | Domain | Ardalis.Specification, Microsoft.Extensions.DependencyInjection.Abstractions |
| Infrastructure | Microsoft.NET.Sdk | Application, Domain | Ardalis.Specification.EntityFrameworkCore, Microsoft.AspNetCore.Identity.EntityFrameworkCore, Microsoft.EntityFrameworkCore.Design (`IncludeAssets` runtime;build;native;contentfiles;analyzers;buildtransitive, `PrivateAssets` all), Microsoft.EntityFrameworkCore.SqlServer, Microsoft.Extensions.Options.ConfigurationExtensions, Microsoft.Extensions.Options.DataAnnotations, Microsoft.IdentityModel.JsonWebTokens. Ek: `<EmbeddedResource Include="Persistence\Seed\cities.json" />` |
| Api | Microsoft.NET.Sdk.Web, `<UserSecretsId>` yukarıdaki | Application, Infrastructure | Microsoft.AspNetCore.Authentication.JwtBearer, Microsoft.AspNetCore.OpenApi, Microsoft.EntityFrameworkCore.Design (aynı Include/PrivateAssets), Scalar.AspNetCore |
| UnitTests | Microsoft.NET.Sdk, `<IsPackable>false</IsPackable>` | Application, Domain, Infrastructure (`..\..\src\...`) | Microsoft.EntityFrameworkCore.InMemory, Microsoft.Extensions.Configuration, Microsoft.NET.Test.Sdk, NSubstitute, xunit, xunit.runner.visualstudio (Include/PrivateAssets Design ile aynı) |

`tests/.../Usings.cs`: `global using Xunit;`

## 4. Domain (namespace `NeNerede.Domain.*`)

- `Common/BaseEntity.cs`: `abstract class BaseEntity { int Id }` ve boş `interface IAggregateRoot`.
- `Common/Slug.cs`: `static string From(string text)`. `ArgumentException.ThrowIfNullOrWhiteSpace`. Her karakter: `ı İ I`→`i`, `ö Ö`→`o`, `ü Ü`→`u`, `ş Ş`→`s`, `ç Ç`→`c`, `ğ Ğ`→`g`, diğerleri `ToLowerInvariant`. `a-z0-9` ise ekle; değilse ve son karakter `-` değilse `-` ekle (başlangıçta `lastWasDash=true`, baştaki tireyi engeller). Sonda `TrimEnd('-')`. Örnekler: "Ümraniye Berberi"→"umraniye-berberi", "ISPARTA Çay Evi"→"isparta-cay-evi", "  Şişli   Kuaför!  "→"sisli-kuafor", "İnegöl Köftecisi"→"inegol-koftecisi".
- `Locations/City.cs`: `City : BaseEntity, IAggregateRoot`; `Name`, `PlateCode`, `List<District> Districts = []`.
- `Locations/District.cs`: `Name`, `CityId`, `City? City`.
- `Categories/Category.cs`: `Name`, `Slug`, `IsActive = true`; `static Category Create(string name)` slug'ı `Slug.From(name)` ile verir.
- `Shops/ShopStatus.cs`: `Draft = 0, Published = 1, Suspended = 2`.
- `Shops/Shop.cs`: `Name`, `Slug`, `Description?`, `Address?`, `Phone?`, `WhatsAppNumber?`, `OwnerId?` (string), `CategoryId`+`Category?`, `CityId`+`City?`, `DistrictId`+`District?`, `Status` (`private set`, varsayılan Draft), `IsDeleted` (`private set`), `CreatedAt`, `UpdatedAt` (varsayılan `DateTime.UtcNow`). Metotlar: `Publish()` (silinmişse `InvalidOperationException`; Status=Published; UpdatedAt güncelle), `Suspend()`, `SoftDelete()` (IsDeleted=true).
- `Users/Roles.cs`: sabitler `Customer`, `Owner`, `Admin`; `All = [Customer, Owner, Admin]`; `SelfService = [Customer, Owner]`.

## 5. Application (namespace `NeNerede.Application.*`)

- `Abstractions/IRepository.cs`: `IRepository<T> : IRepositoryBase<T> where T : class, IAggregateRoot` ve `IReadRepository<T> : IReadRepositoryBase<T>` (aynı kısıt). Gövde boş.
- `Common/Result.cs`: `enum ErrorKind { Validation, Unauthorized, Forbidden, NotFound, Conflict, Locked }`; `sealed record Error(string Code, string Message, ErrorKind Kind)`; `sealed class Result<T>` (özel yapıcı; `IsSuccess => Error is null`; `Error`; `Value` başarısızsa `InvalidOperationException`; `Success(T)`, `Failure(Error)`, `implicit operator Result<T>(Error)`).
- `Common/PagedResponse.cs`: `record PagedResponse<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)`.
- `Locations/LocationResponses.cs`: `CityResponse(int Id, string Name, int PlateCode)`, `DistrictResponse(int Id, int CityId, string Name)`.
- `Locations/Specifications/CitiesOrderedSpec.cs`: `Specification<City, CityResponse>`; `OrderBy PlateCode`, `Select`.
- `Locations/Specifications/DistrictsByCitySpec.cs`: `(int cityId)`; `Where CityId`, `OrderBy Name`, `Select DistrictResponse`.
- `Locations/LocationService.cs`: `ILocationService { ListCitiesAsync; ListDistrictsAsync(cityId) -> null` şehir yoksa }`. Yapıcı: `IReadRepository<City>`, `IReadRepository<District>`. Şehir varlığı `cities.GetByIdAsync` ile.
- `Categories/CategoryService.cs`: aynı dosyada `CategoryResponse(int Id, string Name, string Slug)`, `ActiveCategoriesSpec` (Where IsActive, OrderBy Name, Select), `ICategoryService.ListAsync`, `CategoryService(IReadRepository<Category>)`.
- `Shops/ShopResponses.cs`: `ShopSummaryResponse(int Id, string Name, string Slug, string? Address, string? Phone, string? WhatsAppNumber, string CategoryName, string DistrictName)`.
- `Shops/Specifications/PublishedShopsInDistrictSpec.cs`: üç tür:
  - `internal static class ShopFilters.PublishedInDistrict(ISpecificationBuilder<Shop> query, int districtId, int? categoryId)`: `Where(!IsDeleted && Status == Published && DistrictId == districtId)`; `categoryId` doluysa ikinci `Where(CategoryId == categoryId)`.
  - `PublishedShopsInDistrictSpec : Specification<Shop>` (sayma için; yalnız süzgeç).
  - `PublishedShopsInDistrictPageSpec : Specification<Shop, ShopSummaryResponse>(districtId, categoryId, page, pageSize)`: süzgeç + `OrderBy Name` + `Skip((page-1)*pageSize)` + `Take(pageSize)` + `Select(... s.Category!.Name, s.District!.Name)`.
- `Shops/ShopService.cs`: `IShopService.ListByDistrictAsync(districtId, categoryId, page, pageSize, ct)`. `ShopService(IReadRepository<Shop>)`; sabitler `DefaultPageSize = 20`, `MaxPageSize = 50`. `page = Max(page,1)`; `pageSize <= 0 ? 20 : Min(pageSize, 50)`; önce `CountAsync(PublishedShopsInDistrictSpec)` sonra `ListAsync(PageSpec)`; `PagedResponse` döner.
- `Auth/AuthModels.cs` (öznitelikler yapıcı parametresinde):
  - `RegisterRequest([Required, EmailAddress, MaxLength(256)] Email, [Required, MinLength(8), MaxLength(100)] Password, [Required, MaxLength(100)] FullName, [Required] Role)`
  - `LoginRequest([Required, EmailAddress, MaxLength(256)] Email, [Required, MaxLength(100)] Password)`
  - `RefreshRequest([Required] RefreshToken)`, `LogoutRequest([Required] RefreshToken)`
  - `UserResponse(string Id, string Email, string FullName, IReadOnlyList<string> Roles)`
  - `AuthResponse(string AccessToken, DateTime AccessTokenExpiresAt, string RefreshToken, DateTime RefreshTokenExpiresAt, UserResponse User)`
- `Auth/IAuthService.cs`: `Task<Result<AuthResponse>> RegisterAsync/LoginAsync/RefreshAsync(request, ct)`, `Task LogoutAsync(LogoutRequest, ct)`, `Task<Result<UserResponse>> GetUserAsync(string userId, ct)`.
- `DependencyInjection.cs`: `AddApplication(this IServiceCollection)`: `AddScoped` ILocationService→LocationService, ICategoryService→CategoryService, IShopService→ShopService.

## 6. Infrastructure (namespace `NeNerede.Infrastructure.*`)

### 6.1 Kimlik (`Identity/`)

- `ApplicationUser : IdentityUser`: `FullName` (string.Empty), `CreatedAt` (UtcNow).
- `RefreshToken`: `int Id`, `string UserId`, `ApplicationUser? User`, `string TokenHash` (64 hex), `DateTime CreatedAt`, `DateTime ExpiresAt`, `DateTime? RevokedAt`, `string? ReplacedByTokenHash`, `bool IsActive(DateTime now) => RevokedAt is null && ExpiresAt > now`.
- `JwtOptions`: `SectionName = "Jwt"`; `[Required] Issuer`, `[Required] Audience`, `[Required, MinLength(32)] SigningKey`, `[Range(1,1440)] AccessTokenMinutes = 15`, `[Range(1,365)] RefreshTokenDays = 30`. `CreateSecurityKey()` = `new SymmetricSecurityKey(UTF8(SigningKey))`. `ToValidationParameters()`: ValidateIssuer/Audience/IssuerSigningKey/Lifetime hepsi true, ilgili değerler, `ClockSkew = 30 sn`, `NameClaimType = "name"`, `RoleClaimType = "role"`.
- `TokenService` + `ITokenService` (+ `AccessToken(Value, ExpiresAt)`, `NewRefreshToken(Value, Hash)` kayıtları): yapıcı `IOptions<JwtOptions>`, `TimeProvider`. `CreateAccessToken(user, roles)`: claim'ler `sub`=user.Id, `email`, `name`=FullName, `jti`=Guid.NewGuid("N"), her rol için `role`. `SecurityTokenDescriptor`: Issuer, Audience, IssuedAt=NotBefore=now, Expires=now+AccessTokenMinutes, imza HS256 (`SecurityAlgorithms.HmacSha256`). Üretici: `JsonWebTokenHandler.CreateToken(descriptor)`. `CreateRefreshToken()`: 64 rastgele bayt (`RandomNumberGenerator.GetBytes(64)`) → `Base64Url.EncodeToString` (System.Buffers.Text); özet de döner. `HashRefreshToken(token)` = `Convert.ToHexString(SHA256.HashData(UTF8(token)))`.
- `AuthService(UserManager<ApplicationUser> users, AppDbContext db, ITokenService tokens, TimeProvider clock, IOptions<JwtOptions> jwtOptions) : IAuthService`. Sabit hatalar: `invalid_credentials` (Unauthorized, "E-posta veya şifre hatalı."), `account_locked` (Locked, "Çok fazla hatalı deneme. Lütfen birkaç dakika sonra tekrar deneyin."), `invalid_refresh_token` (Unauthorized, "Oturum süresi doldu. Lütfen tekrar giriş yapın.").
  - **Register:** rol `Roles.SelfService` içinde değilse `invalid_role` (Validation, "Geçersiz hesap türü."). `UserName = Email = Trim(email)`, `FullName` Trim, `CreatedAt = clock`. `users.CreateAsync(user, password)`; başarısızsa `MapIdentityErrors`. `AddToRoleAsync`; başarısızsa kullanıcıyı sil ve hata dön. Sonra `IssueTokensAsync(user, null)`.
  - **Login:** `FindByEmailAsync(Trim)`; yoksa `invalid_credentials`. `IsLockedOutAsync` ise `account_locked`. `CheckPasswordAsync` yanlışsa `AccessFailedAsync` çağır, ardından kilitlendiyse `account_locked`, değilse `invalid_credentials`. Doğruysa `ResetAccessFailedCountAsync` ve `IssueTokensAsync`.
  - **Refresh:** özet hesapla; `db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash)`; yoksa `invalid_refresh_token`. `RevokedAt != null` ise kullanıcının tüm aktif token'larını `RevokedAt = now` yap, `invalid_refresh_token` dön. `ExpiresAt <= now` ise `invalid_refresh_token`. Kullanıcı yok ya da kilitliyse hepsini iptal et, hata dön. Aksi halde `IssueTokensAsync(user, replacing: stored)`.
  - **Logout:** özetle ara; kayıt var ve `RevokedAt` boşsa `RevokedAt = now`, kaydet. Yoksa sessizce çık (tekrar çağrılabilir).
  - **GetUser:** `FindByIdAsync`; yoksa `user_not_found` (NotFound, "Kullanıcı bulunamadı."); varsa `UserResponse` (roller `GetRolesAsync`).
  - **IssueTokensAsync:** roller al; access + refresh üret; `refreshExpires = now + RefreshTokenDays`; `replacing` varsa `RevokedAt = now`, `ReplacedByTokenHash = yeni özet`; yeni `RefreshToken` ekle (özet, CreatedAt, ExpiresAt); `SaveChangesAsync`; `AuthResponse` dön.
  - **MapIdentityErrors:** `DuplicateEmail` veya `DuplicateUserName` kodu varsa `email_taken` (Conflict, "Bu e-posta ile kayıtlı bir hesap zaten var."); yoksa ilk hatanın kodu, tüm açıklamalar birleştirilmiş mesaj, Validation. Beklenen kodlar: `PasswordTooShort`, `PasswordRequiresDigit`.
- `IdentitySetup` (static):
  - `AddIdentityServices(this IServiceCollection, IConfiguration)`: `AddOptions<JwtOptions>().Bind(section).ValidateDataAnnotations().ValidateOnStart()`; `AddIdentityCore<ApplicationUser>` seçenekleri: `RequireUniqueEmail=true`, şifre `RequiredLength=8`, `RequireDigit=true`, `RequireLowercase=true`, `RequireUppercase=false`, `RequireNonAlphanumeric=false`, kilit `AllowedForNewUsers=true`, `MaxFailedAccessAttempts=5`, `DefaultLockoutTimeSpan=5 dk`; `.AddRoles<IdentityRole>().AddEntityFrameworkStores<AppDbContext>()`. `AddSingleton(TimeProvider.System)`, `AddScoped<ITokenService, TokenService>()`, `AddScoped<IAuthService, AuthService>()`.
  - `SeedIdentityAsync(IServiceProvider)`: `Roles.All` içindeki her rolü yoksa oluştur. `Seed:AdminEmail` ve `Seed:AdminPassword` ikisi de doluysa ve kullanıcı yoksa: `ApplicationUser{FullName="Admin", EmailConfirmed=true}` oluştur, `Admin` rolüne ekle.

### 6.2 Kalıcılık (`Persistence/`)

- `AppDbContext(DbContextOptions<AppDbContext>) : IdentityDbContext<ApplicationUser>`: DbSet'ler `Cities`, `Districts`, `Categories`, `Shops`, `RefreshTokens`. `OnModelCreating`: **önce** `base.OnModelCreating`, sonra `ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly)`.
- `EfRepository<T>(AppDbContext) : RepositoryBase<T>(db), IRepository<T>, IReadRepository<T> where T : class, IAggregateRoot` (gövde boş; `using Ardalis.Specification.EntityFrameworkCore`).
- `Configurations/` (hepsi `IEntityTypeConfiguration<T>`):
  - Category: tablo `Categories`; Name zorunlu max 100; Slug zorunlu max 120, benzersiz indeks.
  - City: tablo `Cities`; Name zorunlu max 100; PlateCode benzersiz indeks; Name benzersiz indeks; `HasMany(Districts).WithOne(City).HasForeignKey(CityId).OnDelete(Cascade)`.
  - District: tablo `Districts`; Name zorunlu max 100; `(CityId, Name)` benzersiz indeks.
  - Shop: tablo `Shops`; Name zorunlu 200; Slug zorunlu 220; Description 2000; Address 500; Phone 30; WhatsAppNumber 30; OwnerId 450; `Status` `HasConversion<string>().HasMaxLength(20)`; Slug benzersiz indeks; `(DistrictId, CategoryId, Status)` indeks; Category/City/District ilişkileri `OnDelete(Restrict)`; `HasOne<ApplicationUser>().WithMany().HasForeignKey(OwnerId).OnDelete(Restrict)`; `HasQueryFilter(s => !s.IsDeleted)`.
  - ApplicationUser: FullName zorunlu max 100. RefreshToken: tablo `RefreshTokens`; TokenHash zorunlu 64, benzersiz indeks; ReplacedByTokenHash 64; UserId indeks; `HasOne(User).WithMany().HasForeignKey(UserId).OnDelete(Cascade)`. (İkisi `IdentityConfigurations.cs` içinde.)
- `DatabaseInitializer.InitializeAsync(IServiceProvider, bool includeDemoData, ct)`: scope aç; `db.Database.MigrateAsync` (veritabanı yoksa oluşturur) → `DatabaseSeeder.SeedReferenceDataAsync` → `IdentitySetup.SeedIdentityAsync` → `includeDemoData` ise `SeedDemoShopsAsync`. Hata olursa açıklayıcı mesajla logla ve yeniden fırlat.
- `Seed/DatabaseSeeder`:
  - `StarterCategories`: Berber, Kuaför, Restoran, Kafe, Fırın, Terzi, Tamirci, Oto servis, Eczane, Market.
  - `SeedReferenceDataAsync`: `Cities` boşsa gömülü `cities.json`'u oku, `[{ "il", "plaka", "ilceleri": [..] }]` biçimi, `JsonPropertyName` ile; ilçeleri `Distinct()` yap. Kategoriler boşsa `Category.Create` ile ekle. Kaydet.
  - `SeedDemoShopsAsync`: `Shops.IgnoreQueryFilters().AnyAsync` doluysa çık. İstanbul/Ümraniye bulunur; "Demo Berber Ahmet" (05000000001), "Demo Berber Mehmet" (05000000002) kategorisi Berber, "Demo Kafe Çınar" (05000000003) kategorisi Kafe. Slug = `Slug.From(name)`, Address "Demo Mah. N. Sk. No:N Ümraniye", WhatsAppNumber = telefon, hepsi `Publish()` edilir.
  - `cities.json` kaynağı: eski projede `..\WhatWhere\WhatWhere.Mvc\wwwroot\json\cities.json` (UTF-8, 81 il). Ya da `backend0` içindeki kopya. Embedded resource olarak eklenir.
- `DependencyInjection.AddInfrastructure(this IServiceCollection, IConfiguration)`: `ConnectionStrings:Default` yoksa açıklayıcı `InvalidOperationException` (user-secrets komutunu mesajda göster). `AddDbContext<AppDbContext>(o => o.UseSqlServer(cs, s => s.EnableRetryOnFailure()))`; `AddScoped(typeof(IRepository<>), typeof(EfRepository<>))`; aynısı `IReadRepository<>` için; `AddIdentityServices(configuration)`.

### 6.3 Migration'lar

İki migration, sırayla: `InitialCreate` (20261130143501; Cities, Districts, Categories, Shops) ve `AddIdentity` (20261130150317; 7 Identity tablosu + RefreshTokens + Shops.OwnerId FK). Gerçek `NeNerede1` veritabanında ikisinin kaydı da `__EFMigrationsHistory` içinde olabilir. **Bu yüzden yeniden kurulumda `Persistence/Migrations/` klasörünü dondurulmuş klasörden birebir kopyala.** Sıfırdan üretmek zorundaysan farklı ad/zaman damgası eski veritabanıyla uyuşmaz; yeni bir boş veritabanı kullan.

Yeni migration: `dotnet tool run dotnet-ef migrations add <Ad> -p src/NeNerede.Infrastructure -s src/NeNerede.Api -o Persistence/Migrations`

## 7. Api (namespace `NeNerede.Api.*`)

`appsettings.json`: Logging (Default Information; `Microsoft.AspNetCore` Warning; `Microsoft.EntityFrameworkCore.Database.Command` Warning), `AllowedHosts: "*"`, `Jwt` { Issuer "NeNerede", Audience "NeNerede.Clients", AccessTokenMinutes 15, RefreshTokenDays 30 }, `RateLimiting` { AuthPermitLimit 20 }.
`appsettings.Development.json`: `Jwt:SigningKey` = `dev-only-key-do-not-use-in-production-0123456789abcdef`, `RateLimiting:AuthPermitLimit` = 200.
`Properties/launchSettings.json`: profil `http`, `applicationUrl` `http://localhost:5100`, `launchUrl` `scalar/v1`, `ASPNETCORE_ENVIRONMENT=Development`.

`Program.cs` (sırası önemli):
```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
    {
        bearer.MapInboundClaims = false;                       // "sub" adı "sub" kalsın
        bearer.TokenValidationParameters = jwt.Value.ToValidationParameters();
    });
builder.Services.AddAuthorization();

var authPermitLimit = builder.Configuration.GetValue("RateLimiting:AuthPermitLimit", 20);
builder.Services.AddRateLimiter(limiter =>
{
    limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    limiter.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = authPermitLimit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddCors(o => o.AddPolicy("Development", p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseCors("Development"); app.MapOpenApi(); app.MapScalarApiReference();
    await DatabaseInitializer.InitializeAsync(app.Services, includeDemoData: true);
}
else { app.UseExceptionHandler(); app.UseHsts(); app.UseHttpsRedirection(); }

app.UseRateLimiter(); app.UseAuthentication(); app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapControllers();
app.Run();
public partial class Program;
```
Gerekli using'ler: `System.Threading.RateLimiting`, `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.Extensions.Options`, `NeNerede.Application`, `NeNerede.Infrastructure`, `NeNerede.Infrastructure.Identity`, `NeNerede.Infrastructure.Persistence`, `Scalar.AspNetCore`.

`Common/ResultExtensions.cs`: `static ObjectResult ToProblem(this ControllerBase controller, Error error)`: Validation→400, Unauthorized→401, Forbidden→403, NotFound→404, Conflict→409, Locked→423, diğer 500. `ProblemDetails{Status, Title = error.Message}`, `Extensions["code"] = error.Code`, `ObjectResult{StatusCode}`.

Controller'lar (hepsi `[ApiController]`, birincil yapıcıyla enjeksiyon, `CancellationToken ct`):

| Sınıf | Route | Uç | Davranış |
|---|---|---|---|
| CitiesController(ILocationService) | `api/v1/cities` | `GET` ; `GET {cityId:int}/districts` | liste; ilçelerde `null` ise `NotFound()` |
| CategoriesController(ICategoryService) | `api/v1/categories` | `GET` | `Ok(await ListAsync)` |
| ShopsController(IShopService) | `api/v1/shops` | `GET` | `[FromQuery, BindRequired, Range(1, int.MaxValue)] int districtId`, `[FromQuery] int? categoryId`, `page = 1`, `pageSize = ShopService.DefaultPageSize` |
| AuthController(IAuthService) | `api/v1/auth`, `[EnableRateLimiting("auth")]` | `POST register` (201), `login`, `refresh`, `logout` (204, hep) | başarısızsa `this.ToProblem(result.Error!)` |
| MeController(IAuthService) | `api/v1/me`, `[Authorize]` | `GET` | `User.FindFirstValue("sub")`; yoksa `Unauthorized()`; `GetUserAsync` |

## 8. Testler (37 adet, xUnit: 31 + 6 `DatabaseNameTests`)

Backend0'dan (13): `SlugTests` (4 InlineData + boş metin istisnası), `ShopSpecificationTests` (`Evaluate` ile bellek içi liste: yayında, silinmemiş, ilçe/kategori süzgeci, sıralama, sayfalama), `ShopServiceTests` (NSubstitute ile sahte `IReadRepository<Shop>`; sayfa sınırlama: (0,0)→(1,20), (-3,500)→(1,50), (4,10)→(4,10)).

Yeni (18), `tests/NeNerede.UnitTests/Auth/`:
- `AuthHarness`: `TestClock : TimeProvider` (başlangıç **gerçek** `UtcNow`; çünkü JWT kütüphanesi gerçek saati kullanır; `Advance(TimeSpan)`). `AuthHarness : IDisposable`: bellek içi yapılandırma (Jwt Issuer test-issuer, Audience test-audience, SigningKey 40×'k', 15 dk, 30 gün), EF InMemory (rastgele DB adı), `AddIdentityServices`, `TimeProvider` olarak TestClock; roller tohumlanır. Her çağrı yeni DI scope. Yardımcılar: `RunAsync`, `WithDbAsync`, `RegisterAsync(email="ali@example.com", role="Customer", password="Passw0rd1")`, `LoginAsync`, `RefreshAsync`.
- `RegistrationAndLoginTests`: kayıt (Customer, Owner), token imzası + `sub` + `role`, süre dolması (özel `LifetimeValidator` ile), Admin seçilemez, aynı e-posta büyük/küçük harf farkıyla tekrar kaydedilemez (Conflict `email_taken`), zayıf şifre (`PasswordTooShort`, `PasswordRequiresDigit`), doğru giriş, yanlış şifre = bilinmeyen e-posta (`invalid_credentials`), 5 yanlıştan sonra doğru şifre bile Locked.
- `RefreshTokenTests`: yeni çift ve eskinin emekliliği, zincirleme, eski token tekrarı tüm oturumları kapatır, 31 gün sonra süre dolumu, bilinmeyen token, logout tekrarlanabilir, veritabanında yalnız 64 haneli özet.

`scripts/smoke-test.ps1`: çalışan API'ye gerçek HTTP ile 22 kontrol: `/health` 200; `/cities` 81 il; Owner kaydı 201 ve token + rol; aynı e-posta büyük harfle 409 `email_taken`; Admin seçimi 400 `invalid_role`; kısa şifre, hatalı e-posta, rakamsız şifre 400; `/me` token'sız 401, bozuk token 401, geçerli token 200; yanlış şifre ve bilinmeyen e-posta 401 `invalid_credentials`; doğru giriş 200; refresh 200 ve farklı token; eski token tekrarı 401 `invalid_refresh_token` ve yeni token'ın da iptali; logout 204 ve sonrasında refresh 401; 5. yanlış şifrede 423 `account_locked` ve kilitliyken doğru şifrede de 423. Rastgele e-postalarla (`smoke-<id>@example.com`) hesap açar. Parametre: `-BaseUrl` (varsayılan http://localhost:5100). Ortak yardımcı `Call` ve `Check` fonksiyonları, başarısızlıkta `exit 1`.

## 9. Kurulum adımları (sırayla)

```powershell
New-Item -ItemType Directory backend1-rebuild; cd backend1-rebuild
# 1. Bölüm 2'deki kök dosyaları yaz
dotnet tool restore
# 2. Bölüm 3-7'deki projeleri ve dosyaları yaz (Migrations klasörünü eski sürümden kopyala)
dotnet user-secrets set "ConnectionStrings:Default" "<bağlantı dizesi>" --project src/NeNerede.Api
dotnet build NeNerede.slnx
dotnet test NeNerede.slnx                        # beklenen: 37 geçti
dotnet run --project src/NeNerede.Api --launch-profile http
.\scripts\smoke-test.ps1 -BaseUrl http://localhost:5100   # beklenen: 22 kontrol geçti
```

Başarı ölçütü: derleme uyarısız/hatasız, 37 test geçer, smoke test geçer, `/scalar/v1` açılır, ilk çalıştırmada veritabanı yoksa kendisi oluşur.

## 10. Bilinen tuzaklar

1. `[property: Required]` record'larda çalışma anında 500 verir; öznitelik yapıcı parametresine konur.
2. `Microsoft.EntityFrameworkCore.SqlServer` sürümünü kayan (`10.*`) bırakma, sabitle.
3. `dotnet ef database drop` `--connection` almaz; geçici veritabanını `sqlcmd` ile sil.
4. Test saati gerçek saatten başlamalı; aksi halde JWT "henüz geçerli değil" der.
5. Hız sınırı üretimde 20, geliştirmede 200 (`RateLimiting:AuthPermitLimit`); smoke test sınırı aşmasın.
6. `ShopConfiguration` içindeki `Restrict` silme davranışı SQL Server'daki "multiple cascade paths" hatasını önler.
7. Bağlantı bilgisi ve gerçek `Jwt:SigningKey` depoya/belgeye yazılmaz. Üretimde `Jwt__SigningKey` ortam değişkeni.
8. Parola `sa` yalnız yerel geliştirme içindir; üretimde sınırlı yetkili hesap.

## 11. Bu sürümün kapsamı dışı

Esnaf dükkan yönetimi, menü, randevu, abonelik, e-posta doğrulama, şifre sıfırlama, eşzamanlı refresh koruması. Sonraki sürüm: `backend2`.

## Sonradan eklenen (01.12.2026): sürüm başına veritabanı

Bu sürüm `NeNerede1` veritabanını kullanır. Yeniden kurulumda şunlar **ayrıca** yapılır:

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
3. `src/NeNerede.Api/appsettings.json`: `"Database": { "Name": "NeNerede1" }`.
4. `DatabaseInitializer`: son log satırı `logger.LogInformation("Database {DatabaseName} is ready.", db.Database.GetDbConnection().Database);`.
5. Gizli bağlantı dizesi artık `Database=` içermek zorunda değil (içeriyorsa ayar onu ezer).
6. `tests/NeNerede.UnitTests/DatabaseNameTests.cs` (yeni, 6 test): ayarlanan ad bağlantı dizesindeki adın yerine geçer (sunucu, kullanıcı ve şifre korunur); `Database=` olmayan dizeye ad eklenir; ad `null`, boş ya da boşluksa dize aynen döner (3 InlineData); `"Evil;Password=stolen"` gibi bir ad başka bağlantı ayarı ekleyemez (tamamı veritabanı adı olur, şifre değişmez). `SqlConnectionStringBuilder` ile ayrıştırılarak doğrulanır.

Beklenen toplam test sayısı: **37**.

Silme veya sıfırlama özelliği **eklenmedi**; veritabanı elle silinir.
