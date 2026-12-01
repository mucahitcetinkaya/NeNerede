# 06 – Program.cs turu: uygulama nasıl kuruluyor

Satır numaraları `backend2\src\NeNerede.Api\Program.cs` içindir. Önce bu dosyayı anla: **uygulamanın haritası** budur. Her satır projenin bir klasörüne işaret eder.

## 1. En önemli fikir: iki aşama

`Program.cs` iki aşamadan oluşur. Debug'da 13'ten 59'a "atlamamızın" nedeni bu.

```
AŞAMA 1: "ALIŞVERİŞ LİSTESİ"  (satır 10-48)          builder.Services ...
   Henüz hiçbir şey ÇALIŞMIYOR. Sadece "şu servisler lazım olacak" diye liste yazılıyor.

builder.Build()  (satır 50)                        liste → hazır uygulama (app)

AŞAMA 2: "MUTFAK AÇILIYOR"  (satır 52-75)           app.Use..., app.Map..., app.Run()
   Sıralı ara katmanlar kurulur, uç adresler bağlanır, web sunucusu başlar.
```

Yani 13. satır `AddInfrastructure` "veritabanı servisi gerekecek" diye **listeye yazar**. 59. satırda ise o liste artık **kullanılır**. Aralarında liste okunmaz, sadece yazılır. Bu yüzden F10 ile Program.cs'i 10. satırdan başlayarak sırayla gezmek en doğru ilk adımdır.

## 2. Satır satır

### Satır 1-8: using
"Bu dosyada şu isim alanlarını kısa yazmak istiyorum." Sadece kısayol, çalışmaz.

### Satır 10: `var builder = WebApplication.CreateBuilder(args);`
**builder = "uygulama inşa eden ustası".** Bu satır şunları hazırlar:
- **Ayarları (configuration) toplar**, sırayla: `appsettings.json` → `appsettings.Development.json` → **user-secrets** (yalnız Development) → ortam değişkenleri → komut satırı. Sonrakiler öncekini ezer. Bağlantı dizesi buradan gelir.
- **Hangi ortam?** (`Development`, `Production`): `launchSettings.json`'daki `ASPNETCORE_ENVIRONMENT` değerinden. Satır 52'deki `IsDevelopment()` bunu kullanır.
- **`builder.Services`**: boş bir liste. Bağımlılık enjeksiyonu (DI) servislerini buraya yazıyoruz.
- Loglama ve web sunucusu (Kestrel) ayarları.

### Satır 12: `builder.Services.AddApplication();`
`Application\DependencyInjection.cs` içinde. Dört servisi listeye yazar:

```csharp
services.AddScoped<ILocationService, LocationService>();
services.AddScoped<ICategoryService, CategoryService>();
services.AddScoped<IShopService, ShopService>();
services.AddScoped<IOwnerShopService, OwnerShopService>();
```

Anlamı: "Biri `IShopService` isterse ona `ShopService` yarat ver. `Scoped` = her HTTP isteği için bir tane yarat, istek bitince at."
`AddApplication()` aslında `IServiceCollection` sınıfına eklenmiş bir **extension method**: `this IServiceCollection services` parametresi sayesinde sanki `Services`'in kendi metoduymuş gibi çağrılıyor. Neden ayrı bir metot? Application projesi **kendi servislerini kendi tanıtsın**, Program.cs tek tek bilmesin.

### Satır 13: `builder.Services.AddInfrastructure(builder.Configuration);`
Aynı fikir, Infrastructure için. Yapılandırmayı (`Configuration`) parametre olarak alır çünkü bağlantı dizesini okuması gerek. İçinde olanlar (`Infrastructure\DependencyInjection.cs`):

| Satır | Ne yapıyor |
|---|---|
| 16-20 | `ConnectionStrings:Default`'u ayarlardan oku. Yoksa **anlamlı bir hata ile başlamayı reddet** (user-secrets komutunu gösterir) |
| 22-23 | `AddDbContext<AppDbContext>`: "Biri `AppDbContext` isterse SQL Server'a bağlı olarak yarat". `EnableRetryOnFailure`: bağlantı geçici koparsa tekrar dene |
| 25 | `IRepository<>` istenirse `EfRepository<>` ver. `typeof(...<>)` = **açık generic**: `IRepository<Shop>`, `IRepository<Category>`... için ayrı ayrı yazmaya gerek yok |
| 26 | Aynısı salt okunur `IReadRepository<>` için |
| 28 | `AddIdentityServices`: kimlik ile ilgili her şeyi tanıtır (aşağıda) |

`AddIdentityServices` (`Identity\IdentitySetup.cs`) içinde:
1. `JwtOptions` ayarlarını `Jwt` bölümünden okuyup **doğrular** (`ValidateOnStart`: anahtar 32 karakterden kısaysa uygulama hiç başlamaz).
2. `AddIdentityCore<ApplicationUser>`: şifre kuralları (min 8, rakam), kilitleme (5 deneme, 5 dk), benzersiz e-posta.
3. `.AddRoles<IdentityRole>().AddEntityFrameworkStores<AppDbContext>()`: kullanıcı ve rolleri **bizim veritabanımızda** sakla.
4. `ITokenService`, `IAuthService` ve `TimeProvider` kayıtları.

Sen debugger'da "çok metot var, hepsini atladık" dedin: **doğru.** Bunların hepsi "listeye ekleme". İçine girip tek tek gezmek şart değil. Bilmen gereken: Program.cs'te `AddX()` gördüğünde "X projesi kendi servislerini tanıtıyor" diye oku.

### Satır 16-19: Controller, JSON, hata biçimi, API tarifi
- `AddControllers()`: "`ControllerBase`'ten türeyen sınıfları (`ShopsController` gibi) bul, adreslerini hazırla."
- `AddJsonOptions(...JsonStringEnumConverter)`: enum'lar JSON'da sayı yerine ad olarak çıksın (`"Draft"`).
- `AddProblemDetails()`: hata cevapları standart (`ProblemDetails`) biçimde.
- `AddOpenApi()`: API'nin makine okunur tarifini üret (Scalar bunu okur).

### Satır 22-29: Kimlik doğrulama (authentication) ve yetki (authorization)
- Satır 22: "Kimlik doğrulama şeması: `Bearer` token. Bunu `JwtBearer` doğrular."
- Satır 23-28: JwtBearer'ın kurallarını **sonradan** doldur: `JwtOptions` içindeki anahtar, issuer, audience, süre kuralları. Neden böyle dolaylı? Ayar `builder.Services` aşamasında henüz tam hazır olmayabilir; `Configure<IOptions<JwtOptions>>` "gerektiğinde, ayar hazır olunca çalıştır" der. `MapInboundClaims = false`: token'daki `sub` adı `sub` kalsın, .NET kendi adına çevirmesin.
- Satır 29: `AddAuthorization()`: `[Authorize]` özniteliğinin çalışması için.

Ayrım: **Authentication = "sen kimsin?"** (token geçerli mi) / **Authorization = "buna iznin var mı?"** (rolün Owner mı).

### Satır 31-44: Hız sınırı
"Aynı IP dakikada en çok N istek atabilir" (`auth` politikası, giriş uçlarında). Sayı ayardan gelir (canlı 20, geliştirme 200). Parola tahmin eden saldırıyı yavaşlatır.

### Satır 46-48: CORS
Tarayıcı, farklı adresten gelen web sitesinin API'yi çağırmasını varsayılan olarak yasaklar. Geliştirmede serbest bırakıyoruz (Expo web sürümü için). Mobil uygulamayı etkilemez.

### Satır 50: `var app = builder.Build();`
**Dönüm noktası.** Liste (`builder.Services`) → gerçek bir **DI kabı** (`ServiceProvider`) ve çalıştırılabilir `app`. Bundan sonra `builder.Services`'e ekleme yapılamaz.

### Satır 52-60: yalnız Development
- `UseCors`, `MapOpenApi` (`/openapi/v1.json`), `MapScalarApiReference` (`/scalar/v1`).
- **Satır 59**: `DatabaseInitializer.InitializeAsync(...)`: veritabanı yoksa oluştur, migration'ları uygula, başlangıç verisini ekle. Burada artık **gerçekten SQL Server'a bağlanılıyor**. `app.Services` = az önce kurulan DI kabı; `InitializeAsync` içinde `AppDbContext` istenir ve DI onu yaratıp verir.
- Neden yalnız Development? Canlıda veritabanını uygulama açılışında otomatik değiştirmek riskli: iki sunucu aynı anda migration çalıştırabilir, hatalı migration canlı veriyi bozabilir. Canlıda ayrı, kontrollü bir adım olacak.

### Satır 61-66: Development dışında
Beklenmeyen hata sayfası, HSTS (tarayıcıya "hep HTTPS"), HTTP→HTTPS yönlendirme.

### Satır 68-70: ara katmanlar (middleware) ve SIRA
```
istek → UseRateLimiter → UseAuthentication → UseAuthorization → endpoint
```
Sıra önemli: önce hız sınırı, sonra "kimsin" (token'ı oku, `User`'ı doldur), sonra "izin var mı". Authorization, Authentication'dan önce olursa kullanıcı henüz bilinmediği için herkes reddedilir.

### Satır 72-73: uç adresler
- `MapGet("/health", ...)`: küçük bir uç; controller'a gerek yok. "Uygulama ayakta mı?" kontrolü.
- `MapControllers()`: AddControllers ile bulunan controller'ların adreslerini (`[Route]`) gerçekten bağla.

### Satır 75: `app.Run();`
Kestrel web sunucusunu başlatır ve **burada bekler**. Uygulama kapanana kadar program bu satırda durur. İstekler artık 68-73'te kurduğumuz yoldan geçer.

### Satır 77: `public partial class Program;`
Gelecekteki entegrasyon testlerinin (`WebApplicationFactory<Program>`) uygulamayı başlatabilmesi için `Program` sınıfını görünür yapar. Şimdilik kullanılmıyor.

## 3. Hangi satır ne zaman çalışır?

| Zaman | Satırlar | Sıklık |
|---|---|---|
| Açılışta, liste yazma | 10-48 | 1 kez |
| Açılışta, kurulum | 50-75 | 1 kez |
| Her HTTP isteğinde | 68 → 69 → 70 → controller | her istek |

Yani debug'da Program.cs'e bir kez uğrarsın. **Her isteğin yolu ayrı bir yolculuktur** (rehber bölüm 4).

## 4. Kendin dene (10 dakika)

1. Breakpoint: `Program.cs` satır **10**. F5.
2. **Yalnız F10** ile satır satır in. Her satırda: "bu liste mi yazıyor, çalıştırıyor mu?" diye sor.
3. Satır 12'de bir kez **F11**: `Application\DependencyInjection.cs`'e gir, dört `AddScoped` gör, **Shift+F11** ile geri çık.
4. Satır 13'te de **F11**, satır 16'da `connectionString`'i gör (şifreyi paylaşma), sonra **Shift+F11**.
5. Satır 50'ye (`Build`) gelince Locals'ta `builder` ve `app`'e bak. `builder.Services.Count` yüzlerce olur: sadece sizin 6-7 servisiniz değil, .NET'in kendi servisleri de var.
6. Satır 59'da F11: `DatabaseInitializer`'a gir, geri çık.
7. Satır 75'te F10 yapma, F5 ile devam et. Tarayıcı açılır.

Sorular (kendine):
- 12. satır olmasa ne olur? (`/api/v1/shops` çağrılınca `IShopService` bulunamayıp 500 verir.)
- 69 ile 70 yer değiştirse? (Yukarıda açıkladım.)
- 59'u silsek? (Veritabanı yoksa uygulama ilk istekte hata verir.)

## 5. Sonra ne?

Program.cs'i anladıktan sonra projeyi **katman katman** geziyoruz (rehber bölüm 3): Domain → Application → Infrastructure → Api. Debug'a ancak o zaman geri dönüyoruz; o zaman "neden buraya geldik" sorusunun cevabı hazır olur.
