# backend2 – Yeniden Kurulum Belgesi (yapay zekâ için)

**Amaç:** `backend2` klasörünü sıfırdan yeniden üretmek.
**Doğruluk kaynağı:** Klasör duruyorsa kod orada. Çelişki olursa kod geçerlidir, belgeyi düzelt. Bu klasör güncel çalışma sürümü; yeniden kurulumu **yeni** bir klasöre yap.

backend2 = `backend1` + esnaf dükkan yönetimi. Önce `..\backend1\YENIDEN-KURULUM.md` dosyasını uygula (kök dosyalar, paket sürümleri, kimlik, testler, tuzaklar; kimlik tarafı tamamen aynı), sonra aşağıdaki **farkları** ekle. Yeni NuGet paketi **yok**, `Directory.Packages.props` aynı.

---

## 1. Kapsam farkı

- Esnaf (`Owner`) kendi dükkanını oluşturur, düzenler, haftalık çalışma saatlerini girer, yayınlar/yayından kaldırır, siler.
- Herkese açık dükkan sayfası: `GET /api/v1/shops/{slug}`.
- Karar: [ADR-006](../docs/adr/006-sahiplik-ve-slug.md): sahiplik sorgunun parçasıdır (başkasının dükkanı = 404), slug ilk üretimden sonra sabittir.

## 2. Domain farkları (`NeNerede.Domain`)

- `Common/Slug.cs`'a iki metot ekle:
  - `public static string BaseFor(string text)`: `From(text)` boşsa `"dukkan"`; 200 karakterden uzunsa ilk 200 karakter (`TrimEnd('-')`).
  - `public static string Unique(string text, IReadOnlySet<string> taken)`: `BaseFor` boş değilse ve `taken` içinde yoksa onu döndür; aksi halde `n = 2, 3, …` için `$"{baseSlug}-{n}"` ilk boş olanı.
- `Shops/ShopWorkingHour.cs` (yeni): `ShopWorkingHour : BaseEntity` (aggregate root DEĞİL); `int ShopId`, `Shop? Shop`, `DayOfWeek Day`, `bool IsClosed`, `TimeOnly? OpensAt`, `TimeOnly? ClosesAt`.
- `Shops/Shop.cs`:
  - `public List<ShopWorkingHour> WorkingHours { get; set; } = [];`
  - `UpdateDetails(string name, string? description, string? address, string? phone, string? whatsAppNumber, int categoryId, District district)`: alanları atar, `CityId = district.CityId`, `DistrictId = district.Id`, `UpdatedAt = UtcNow`. Slug'a **dokunmaz**.
  - `Unpublish()`: `Status != Published` ise `InvalidOperationException("Only a published shop can be unpublished.")`; aksi halde `Status = Draft`, `UpdatedAt` güncelle.
  - Mevcut `Publish()`, `Suspend()`, `SoftDelete()` aynı.

## 3. Application farkları (`NeNerede.Application`)

- `Common/Result.cs`: `public static implicit operator Result<T>(T value) => Success(value);` ekle (mevcut `Error` dönüşümü kalır).
- `Shops/ShopResponses.cs`: `ShopDetailResponse(int Id, string Name, string Slug, string? Description, string? Address, string? Phone, string? WhatsAppNumber, string CategoryName, string CityName, string DistrictName, IReadOnlyList<WorkingHourResponse> WorkingHours)` ekle.
- `Shops/ShopService.cs`: `IShopService`'e `Task<ShopDetailResponse?> GetBySlugAsync(string slug, CancellationToken ct = default)` ekle. `shops.FirstOrDefaultAsync(new PublishedShopBySlugSpec(slug))`; yoksa `null`; varsa `ShopDetailResponse` (ad alanları `Category?.Name ?? ""`, `City?.Name`, `District?.Name`; saatler `OwnerShopService.ToWorkingHours(shop)`). `using NeNerede.Application.Shops.Management;`.
- `Shops/Specifications/OwnerShopSpecs.cs` (yeni, hepsi `public sealed`):
  - `ShopsOfOwnerSpec(string ownerId) : Specification<Shop>`: `Where(OwnerId == ownerId)`, `Include` Category, District, WorkingHours, `OrderByDescending(CreatedAt)`.
  - `ShopOfOwnerSpec(int shopId, string ownerId) : Specification<Shop>`: `Where(Id == shopId && OwnerId == ownerId)`, aynı üç `Include`. **Sahiplik kontrolü budur**; ayrı bir `if` yazma.
  - `SlugsLikeSpec(string baseSlug) : Specification<Shop, string>`: `IgnoreQueryFilters()` (silinmişler dahil), `Where(Slug == baseSlug || Slug.StartsWith(baseSlug + "-"))`, `Select(Slug)`.
  - `PublishedShopBySlugSpec(string slug) : Specification<Shop>`: `Where(Slug == slug && !IsDeleted && Status == Published)`, `Include` Category, City, District, WorkingHours.
- `Shops/Management/OwnerShopModels.cs` (yeni; doğrulama öznitelikleri **yapıcı parametrelerinde**):
  - `ShopDetailsRequest([Required, StringLength(200, MinimumLength = 2)] Name, [Range(1,int.MaxValue)] CategoryId, [Range(1,int.MaxValue)] DistrictId, [MaxLength(2000)] string? Description, [MaxLength(500)] string? Address, [RegularExpression(@"^\+?[0-9 ]{10,20}$", ErrorMessage = "Telefon numarası geçersiz.")] string? Phone, [RegularExpression(aynı, ErrorMessage = "WhatsApp numarası geçersiz.")] string? WhatsAppNumber)`. İl, ilçeden bulunur; istekte `CityId` yok.
  - `WorkingHourItem(DayOfWeek Day, bool IsClosed, TimeOnly? OpensAt, TimeOnly? ClosesAt)`, `SetWorkingHoursRequest([Required] IReadOnlyList<WorkingHourItem> Days)`, `WorkingHourResponse(DayOfWeek Day, bool IsClosed, TimeOnly? OpensAt, TimeOnly? ClosesAt)`.
  - `OwnerShopResponse(int Id, string Name, string Slug, string? Description, string? Address, string? Phone, string? WhatsAppNumber, int CategoryId, string CategoryName, int CityId, int DistrictId, string DistrictName, string Status, DateTime CreatedAt, DateTime UpdatedAt, IReadOnlyList<WorkingHourResponse> WorkingHours)`.
- `Shops/Management/OwnerShopService.cs` (yeni): `IOwnerShopService` ve `OwnerShopService(IRepository<Shop> shops, IReadRepository<Category> categories, IReadRepository<District> districts)`. Metotlar ve davranış:
  - Sabit hatalar: `shop_not_found` (NotFound, "Dükkan bulunamadı."), `shop_suspended` (Forbidden, "Bu dükkan yönetici tarafından durduruldu.").
  - `CreateAsync(ownerId, request)`: referansları doğrula (`ValidateReferencesAsync`: kategori `GetByIdAsync` ve `IsActive`, yoksa `category_invalid` Validation "Kategori geçersiz."; ilçe yoksa `district_invalid` "İlçe geçersiz."). `name = Trim`. `taken = ListAsync(SlugsLikeSpec(Slug.BaseFor(name)))`. `new Shop{OwnerId, Name, Slug = Slug.Unique(name, taken)}` + `UpdateDetails(...)`. `shops.AddAsync`. Sonra `shop.Category = category; shop.District = district` (ek sorgu olmadan yanıt için). `ToResponse`.
  - `ListAsync(ownerId)`: `ShopsOfOwnerSpec`. `GetAsync`: `FirstOrDefaultAsync(ShopOfOwnerSpec)`; yoksa `shop_not_found`.
  - `UpdateAsync`: dükkanı sahiple getir (yoksa 404) → referansları doğrula → `UpdateDetails` → `shops.UpdateAsync`. Slug değişmez.
  - `SetWorkingHoursAsync`: dükkan (yoksa 404) → `FindWorkingHoursProblem` (tam 7 öğe ve 7 farklı gün, yoksa "Haftanın yedi gününün her biri tam bir kez gönderilmelidir."; açık günde saat yoksa "`{Day}`: açık günler için açılış ve kapanış saati gerekir."; `ClosesAt <= OpensAt` ise "`{Day}`: kapanış saati açılış saatinden sonra olmalıdır."; hata kodu `working_hours_invalid`, Validation) → her gün için mevcut satırı **yerinde güncelle**, yoksa `ShopWorkingHour` ekle (`IsClosed`, kapalıysa saatler `null`) → `UpdatedAt` → `UpdateAsync`. Sil-ekle kullanma (benzersiz indeks çarpışması).
  - `PublishAsync`: 404 → `Suspended` ise `shop_suspended` → zaten `Published` ise olduğu gibi dön → `Phone` ve `WhatsAppNumber` ikisi de boş/boşluksa `shop_incomplete` (Validation, "Yayınlamak için telefon veya WhatsApp numarası girin.") → `shop.Publish()` → `UpdateAsync`.
  - `UnpublishAsync`: 404 → `Suspended` ise `shop_suspended` → `Draft` ise olduğu gibi → `Unpublish()` → `UpdateAsync`.
  - `DeleteAsync` → `Task<Error?>`: 404 ise `ShopNotFound`; değilse `SoftDelete()`, `UpdateAsync`, `null`.
  - `Clean(string?)`: boşsa `null`, değilse `Trim`. `ToResponse(Shop)` (`Status.ToString()`), `ToWorkingHours(Shop)`: sıralama pazartesi başta, pazar sonda (`Day == Sunday ? 7 : (int)Day`). İkisi `internal static`.
- `DependencyInjection.cs`: `AddScoped<IOwnerShopService, OwnerShopService>()`.

## 4. Infrastructure farkları

- `Persistence/Configurations/ShopWorkingHourConfiguration.cs` (yeni): tablo `ShopWorkingHours`; `HasIndex(ShopId, Day).IsUnique()`; `OpensAt` ve `ClosesAt` `HasColumnType("time(0)")`; `HasOne(Shop).WithMany(s => s.WorkingHours).HasForeignKey(ShopId).OnDelete(Cascade)`; `HasQueryFilter(w => !w.Shop!.IsDeleted)`. `AppDbContext`'e DbSet **eklenmez**; konfigürasyon `ApplyConfigurationsFromAssembly` ile alınır.
- Migration: `20261201053811_AddShopWorkingHours` (yalnız `ShopWorkingHours` tablosu + `IX_ShopWorkingHours_ShopId_Day`). Üç migration'ı (`InitialCreate`, `AddIdentity`, `AddShopWorkingHours`) ve `AppDbContextModelSnapshot.cs`'i dondurulmuş klasörden **birebir kopyala**; sıfırdan üretirsen yeni boş veritabanı kullan.

## 5. Api farkları

- `Program.cs`: `builder.Services.AddControllers().AddJsonOptions(json => json.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));` (enum'lar yazı olarak: `"Monday"`, `"Draft"`). Başka değişiklik yok.
- `Controllers/ShopsController.cs`: `[HttpGet("{slug}")] GetBySlug(string slug)`: `shops.GetBySlugAsync`; `null` ise `NotFound()`.
- `Controllers/OwnerShopsController.cs` (yeni): `[ApiController] [Route("api/v1/owner/shops")] [Authorize(Roles = Roles.Owner)]`, yapıcıda `IOwnerShopService`. `OwnerId => User.FindFirstValue("sub")!`.

  | Uç | Eylem |
  |---|---|
  | `GET ""` | `ListAsync` |
  | `GET "{shopId:int}"` | `GetAsync` |
  | `POST ""` | `CreateAsync` → `CreatedAtAction(nameof(Get), new { shopId }, value)` (201) |
  | `PUT "{shopId:int}"` | `UpdateAsync` |
  | `PUT "{shopId:int}/working-hours"` | `SetWorkingHoursAsync` |
  | `POST "{shopId:int}/publish"` | `PublishAsync` |
  | `POST "{shopId:int}/unpublish"` | `UnpublishAsync` |
  | `DELETE "{shopId:int}"` | `DeleteAsync`; `null` ise 204 |

  Başarısızlıkta `this.ToProblem(error)`. Esnaf kimliği asla istekten alınmaz.

## 6. Testler (61 = 31 + 24 + 6 `DatabaseNameTests`)

Test projesi csproj'unda değişiklik yok.

- `SlugUniqueTests` (4): boş küme → olduğu gibi; dolu → ilk boş numara (`-2`, `-3` aralığı boşluklu: {x, x-2, x-4} → x-3); latin harfsiz ad → `dukkan`, `dukkan-2`; 500 karakterlik ad → 200 karakter.
- `Shops/ShopHarness`: EF InMemory (`new AppDbContext(options)`), **sahte nesne yok**: gerçek `EfRepository<Shop/Category/District>`, gerçek `OwnerShopService` ve `ShopService`. Tohum: il "Test İl" (plaka 99) + ilçeler "Ümraniye", "Kadıköy"; kategoriler "Berber" (aktif) ve "Eski kategori" (`IsActive = false`). Sabitler `OwnerA = "owner-a"`, `OwnerB = "owner-b"`. Yardımcılar: `Details(name, phone, whatsApp, districtId)`, `CreateAsync(ownerId, name)`, `Week(opens, closes)` (pazartesi–cumartesi 09:00–18:00, pazar kapalı).
- `Shops/OwnerShopServiceTests` (20): taslak + slug + ilçenin ili; aynı ad → `-2`, `-3` (farklı sahiplerle ve farklı yazımla); silinmiş slug yeniden verilmez; pasif/bilinmeyen kategori ve bilinmeyen ilçe reddedilir; boş isteğe bağlı alanlar `null`; sahip yalnız kendi dükkanlarını görür; başkasının dükkanı için **altı işlemin hepsi** (`Get`, `Update`, `SetWorkingHours`, `Publish`, `Unpublish`, `Delete`) `shop_not_found`/NotFound ve gerçek sahibin verisi değişmemiş; olmayan kimlik aynı cevap; güncelleme slug'ı korur ve ilçeyi değiştirir; yayın → genel liste ve sayfada görünür, yayından kaldırınca kaybolur; telefon yok → `shop_incomplete`, yalnız WhatsApp yeter; iki kez yayınla/kaldır zararsız; silinen dükkan sahibe ve herkese görünmez; çalışma saatleri kurulur ve değiştirilir (7 gün, pazartesi ilk, pazar son); genel sayfa saatleri gösterir; kapalı günün saatleri yok sayılır; 6 gün veya tekrarlı gün reddedilir; saatsiz açık gün ve ters saat reddedilir; reddedilen istek eski saatleri bozmaz.

`scripts/smoke-test.ps1`: backend1'in 22 kontrolüne ek olarak **27 dükkan yönetimi kontrolü** (toplam 49). `Call` içinde `ConvertTo-Json -Depth 6`. Ek kontroller: token'sız 401, Customer 403, oluşturma 201 + `Draft` + slug, aynı ad `-2`, boş ad / hatalı telefon 400, bilinmeyen kategori `category_invalid`, taslak genel sayfada 404, çalışma saatleri 200 (7 gün, `Monday` ilk) ve hatalı saat `working_hours_invalid`, değiştirme 200, telefonsuz yayın `shop_incomplete`, ikinci esnafın GET/PUT/publish/DELETE'i 404 ve listesi boş, düzenleme (slug aynı), yayın, genel sayfa (saatler + ilçe adı), ilçe listesinde görünme, sahibin listesi ≥ 3, yayından kaldırma ve genel sayfada 404, silme 204 ve sonra 404, silinmiş slug yeniden verilmez (`slug-N`). İl ve ilçe kimlikleri betik içinde `/cities` ve `/cities/{id}/districts` ile bulunur (İstanbul/Ümraniye), kategori `berber` slug'ından.

## 7. Doğrulama

```powershell
dotnet build NeNerede.slnx
dotnet test NeNerede.slnx                          # beklenen: 61 geçti
# Geçici veritabanıyla (NeNerede2 veritabanına dokunma): ad ayarını ortam değişkeniyle ez
$env:Database__Name = "NeNerede_E2E"
$env:ASPNETCORE_ENVIRONMENT = "Development"; $env:ASPNETCORE_URLS = "http://localhost:5199"
dotnet run --project src/NeNerede.Api --no-launch-profile      # ayrı pencerede
.\scripts\smoke-test.ps1 -BaseUrl http://localhost:5199        # beklenen: All checks passed (49)
# iş bitince geçici veritabanını sqlcmd ile sil (yalnız tam adı NeNerede_E2E olan)
```

## 8. Yeni tuzaklar

1. `ShopOfOwnerSpec`'i atlayıp önce `GetByIdAsync` ile dükkan getirmek ve sahibi sonra karşılaştırmak yasak: başkasının dükkanının var olduğunu sızdırır (ADR-006). Her yeni esnaf ucu (menü, hizmet, randevu) sahipliği aynı yolla kontrol etmeli.
2. Çalışma saatlerini sil-ekle ile değiştirme; mevcut satırı güncelle.
3. `SlugsLikeSpec` `IgnoreQueryFilters()` kullanır: silinmiş dükkanların slug'ı dolu sayılır (sütun benzersiz).
4. `Result<T>`'ye örtülü `T` dönüşümü eklenince `Result<Error>` kullanma (belirsizlik).
5. Aynı anda iki istek aynı slug'ı üretirse benzersiz indeks 500 verir (bilinen eksik).
6. PowerShell'de test hesabı JSON'unda `$null` alanlar `null` olarak gider; `-Depth` verilmezse iç içe liste kesilir.

## Sonradan eklenen (01.12.2026): sürüm başına veritabanı

Bu sürüm `NeNerede2` veritabanını kullanır. Yeniden kurulumda şunlar **ayrıca** yapılır:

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
3. `src/NeNerede.Api/appsettings.json`: `"Database": { "Name": "NeNerede2" }`.
4. `DatabaseInitializer`: son log satırı `logger.LogInformation("Database {DatabaseName} is ready.", db.Database.GetDbConnection().Database);`.
5. Gizli bağlantı dizesi artık `Database=` içermek zorunda değil (içeriyorsa ayar onu ezer).
6. `tests/NeNerede.UnitTests/DatabaseNameTests.cs` (yeni, 6 test): ayarlanan ad bağlantı dizesindeki adın yerine geçer (sunucu, kullanıcı ve şifre korunur); `Database=` olmayan dizeye ad eklenir; ad `null`, boş ya da boşluksa dize aynen döner (3 InlineData); `"Evil;Password=stolen"` gibi bir ad başka bağlantı ayarı ekleyemez (tamamı veritabanı adı olur, şifre değişmez). `SqlConnectionStringBuilder` ile ayrıştırılarak doğrulanır.

Beklenen toplam test sayısı: **61**.

Silme veya sıfırlama özelliği **eklenmedi**; veritabanı elle silinir.
