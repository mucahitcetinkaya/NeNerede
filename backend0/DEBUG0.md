# DEBUG0 – backend0'ı tanıyalım ve debug edelim

Bu belge iki bölümden oluşur: **A) haritayı oku** (bu sürüm ne yapıyor, dosyalar nerede, istek nereden nereye gidiyor), **B) debug adımları** (Visual Studio'da sırayla). Önce A'yı oku, sonra B'ye geç. Takıldığın her yerde bana sor.

**Önce şunu oku:** `docs/08-TEMEL-KAVRAMLAR.md`. Restoran benzetmesi (Api = garson, Application = aşçıbaşı, Domain = menü tanımı, Infrastructure = depocu), HTTP/URL kelimeleri, interface/abstract/generic/DI gibi kavramlar ve backend0'daki her dosyanın tek satırlık açıklaması orada. Takıldığın kelime olursa önce oraya bak.

Yardımcı belgeler: `docs/05-OGRENME-REHBERI.md` (kavramlar), `docs/06-PROGRAM-CS-TURU.md` (Program.cs), `docs/07-VERITABANI-NASIL-OLUSUR.md` (veritabanı). Bu sürümdeki **bütün sınıf ve metotların üstünde artık Türkçe açıklama var**; debug sırasında bir metodun üstüne fareyle gelirsen Visual Studio açıklamayı gösterir.

---

# BÖLÜM A: Harita

## A1. backend0 ne yapıyor?

Sadece **okuma** uçları var. Kimse bir şey yazamaz, giriş yoktur.

| Uç | Ne verir |
|---|---|
| `GET /health` | `{"status":"ok"}` (uygulama ayakta mı) |
| `GET /api/v1/cities` | 81 il |
| `GET /api/v1/cities/{cityId}/districts` | ilin ilçeleri (il yoksa 404) |
| `GET /api/v1/categories` | aktif kategoriler |
| `GET /api/v1/shops?districtId=&categoryId=&page=&pageSize=` | yayındaki dükkanlar, sayfalı (`districtId` zorunlu) |

Açılışta (Development) uygulama **veritabanını kendisi kurar**: `NeNerede0` veritabanı, tablolar, 81 il, 975 ilçe, 10 kategori, 3 demo dükkan.

## A2. Klasörler ve dosyalar (ne işe yarıyor)

```
backend0/
├─ NeNerede.slnx                       çözüm: 5 projeyi bir arada açar
├─ Directory.Build.props               ortak ayar: net10.0, Nullable
├─ Directory.Packages.props            NuGet paket sürümleri tek yerde
├─ dotnet-tools.json                   dotnet-ef aracı (migration komutları)
│
├─ src/
│  ├─ NeNerede.Domain/                 [1] İŞ KAVRAMLARI (hiçbir şeye bağlı değil)
│  │   ├─ Common/BaseEntity.cs         her varlığın atası (Id) + IAggregateRoot etiketi
│  │   ├─ Common/Slug.cs               "Ümraniye Berberi" -> "umraniye-berberi"
│  │   ├─ Locations/City.cs, District.cs
│  │   ├─ Categories/Category.cs
│  │   └─ Shops/Shop.cs, ShopStatus.cs dükkan ve durumu (Draft/Published/Suspended)
│  │
│  ├─ NeNerede.Application/            [2] İŞ KURALLARI (yalnız Domain'i bilir)
│  │   ├─ Abstractions/IRepository.cs  "veriyi böyle getiririm" sözleşmesi
│  │   ├─ Common/PagedResponse.cs      sayfalı cevap kutusu
│  │   ├─ Locations/                   LocationService + Specifications/ (il, ilçe sorguları) + cevap şekilleri
│  │   ├─ Categories/CategoryService.cs  kategori servisi + sorgusu
│  │   ├─ Shops/ShopService.cs         dükkan listesi servisi
│  │   ├─ Shops/Specifications/        dükkan sorguları (sayma + sayfa)
│  │   └─ DependencyInjection.cs       servisleri "alışveriş listesine" yazar
│  │
│  ├─ NeNerede.Infrastructure/         [3] DIŞ DÜNYA (Application'ın sözleşmelerini gerçekleştirir)
│  │   ├─ Persistence/AppDbContext.cs  EF Core veritabanı nesnesi, tablolar
│  │   ├─ Persistence/EfRepository.cs  repository'nin tek gerçeği
│  │   ├─ Persistence/Configurations/  tablo kuralları (uzunluk, benzersiz indeks...)
│  │   ├─ Persistence/Migrations/      şema geçmişi (InitialCreate)
│  │   ├─ Persistence/Seed/            cities.json + DatabaseSeeder
│  │   ├─ Persistence/DatabaseInitializer.cs  açılışta veritabanını kurar
│  │   ├─ Persistence/DatabaseName.cs  veritabanı adını NeNerede0 yapar
│  │   └─ DependencyInjection.cs       veritabanı + repository kayıtları
│  │
│  └─ NeNerede.Api/                    [4] KAPI (HTTP)
│      ├─ Program.cs                   başlangıç: servis kayıtları, ara katmanlar, adresler
│      ├─ Controllers/                 CitiesController, CategoriesController, ShopsController
│      ├─ appsettings.json             ayarlar (Database:Name = NeNerede0)
│      └─ Properties/launchSettings.json   F5 ayarı (adres, ortam)
│
└─ tests/NeNerede.UnitTests/           13 + 6 test (xUnit)
```

## A3. Kim kimi bilir? (bağımlılık yönü)

```
        Api ─────────────┐
         │               │
         ▼               ▼
    Application ◄─── Infrastructure
         │               │
         ▼               │
      Domain ◄───────────┘
```

Ok "bilir/kullanır" demek. Domain hiçbir şeyi bilmez. Application, Infrastructure'ı **bilmez**: sadece arayüz (`IRepository`) tanımlar. Gerçeğini (`EfRepository`) Infrastructure yazar, ikisini birbirine **çalışma anında** DI bağlar.

## A4. İki akış

### Akış 1: Uygulama açılırken (bir kez)

```
F5
 └─ Program.cs
     ├─ AŞAMA 1: liste yazma
     │    AddApplication()            → 3 servis listeye yazıldı
     │    AddInfrastructure(config)   → bağlantı dizesi okundu, DatabaseName.Apply ile adı NeNerede0 yapıldı,
     │                                   AppDbContext + EfRepository listeye yazıldı
     │    AddControllers, AddProblemDetails, AddOpenApi, AddCors
     ├─ Build()                       → liste hazır uygulama oldu
     └─ AŞAMA 2:
          (Development) Scalar + OpenAPI açıldı
          DatabaseInitializer.InitializeAsync:
              MigrateAsync            → NeNerede0 yoksa OLUŞTURULUR, tablolar kurulur
              SeedReferenceDataAsync  → 81 il + 975 ilçe + 10 kategori
              SeedDemoShopsAsync      → 3 demo dükkan (Ümraniye)
          MapGet(/health), MapControllers
          Run()                       → sunucu başladı, istek bekliyor
```

### Akış 2: Bir istek geldiğinde: örnek `GET /api/v1/shops?districtId=5`

```
Tarayıcı / Scalar
 └─ Kestrel (web sunucusu)
     └─ Model bağlama: districtId zorunlu mu? aralık geçerli mi?   (hata → 400, controller'a girilmez)
         └─ ShopsController.List                           [Api]
             └─ ShopService.ListByDistrictAsync            [Application]  page/pageSize sınırlanır
                 ├─ shops.CountAsync(PublishedShopsInDistrictSpec)      toplam kaç dükkan?
                 └─ shops.ListAsync(PublishedShopsInDistrictPageSpec)   bu sayfanın dükkanları
                      │  "shops" = IReadRepository<Shop> (arayüz)
                      ▼
                    EfRepository<Shop>                      [Infrastructure]
                      ▼
                    AppDbContext → EF Core → SQL Server (SELECT ... WHERE ... OFFSET/FETCH)
                      ▼
 ◄── PagedResponse<ShopSummaryResponse> ── JSON ──
```

Diğer uçlar aynı yolu izler: **Controller → Service → Specification → EfRepository → SQL Server**.

## A5. Sözlük (6 kelime)

- **DI (bağımlılık enjeksiyonu):** sınıf ihtiyacını kendisi yaratmaz, yapıcıdan ister; kim vereceğine Program.cs karar verir.
- **Specification:** bir sorgunun kendi sınıfında yazılmış hali ("yayındaki, bu ilçedeki dükkanlar").
- **Repository:** veriyi getiren/kaydeden nesne. Biz tek bir genel `EfRepository<T>` kullanırız.
- **Migration:** veritabanı şemasının sürüm geçmişi. Açılışta `MigrateAsync` bekleyenleri uygular.
- **Seed:** başlangıç verisi (iller, kategoriler).
- **Slug:** adres için güvenli kısa ad.

---

# BÖLÜM B: Debug adımları

**Genel kurallar:** Her adımda tek amaç var. Breakpoint = kodu durdurmak istediğin satır (**F9**). Satır numaraları **backend0'ın şu anki** halidir; kod değişirse metot adına bak. Dosya aramak için **Ctrl+T**.
Kısayollar: **F5** devam/başlat, **F10** bir satır (içine girmeden), **F11** içine gir, **Shift+F11** metottan çık, **Shift+F5** durdur. Pencereler: **Locals/Autos** (değişkenler), **Call Stack** (kim kimi çağırdı), **Watch**.
Şifre içeren değerleri bana yapıştırma.

## D0: Hazırlık (10 dk)

1. Eski bir uygulama açıksa kapat (port 5100 boş olmalı): `http://localhost:5100/health` açılmıyorsa boş.
2. Visual Studio → **File → Open → Project/Solution** → `C:\Users\Meyer\Desktop\MMCClaude\NeNerede\backend0\NeNerede.slnx`.
3. Solution Explorer'da `NeNerede.Api` → sağ tık → **Set as Startup Project**.
4. Üstte profil listesinden **http** seç.
5. Henüz F5 yapma.

**Bana yaz:** çözümde kaç proje görünüyor, adları? Solution Explorer'da `src` ve `tests` klasörlerini görüyor musun?

## D1: Program.cs'i satır satır (15 dk)

**Amaç:** "iki aşama" fikrini görmek: liste yazma / çalıştırma.

| Dosya | Satır | Ne |
|---|---|---|
| `NeNerede.Api\Program.cs` | 8 | `var builder = ...` |

1. Satır 8'e breakpoint koy, **F5**.
2. Durunca **yalnız F10** ile ilerle. Her satırda kendine sor: "bu satır liste mi yazıyor, bir şey mi çalıştırıyor?"
3. Satır 11'de bir kez **F11**: `Application\DependencyInjection.cs` açılır. 3 satır `AddScoped` var. **Shift+F11** ile geri çık.
4. Satır 12'de **F11**: `Infrastructure\DependencyInjection.cs`. Çok metot var, hepsinde girmene gerek yok; **Shift+F11**.
5. Satır 23'e (`var app = builder.Build();`) gelince **Locals**'ta `builder` ve `app`'e bak.
6. Satır 32'ye (`InitializeAsync`) gelince F10 ile geç, uygulama biraz bekleyebilir (veritabanı kuruluyor).
7. Satır 46'da (`app.Run()`) **F5** ile devam et. Tarayıcıda Scalar açılır.

**Bana yaz:**
1. 8-21. satırlar için "liste yazıyor" mu diyorsun? Hangi satır seni şaşırttı?
2. 23. satırdan sonra `builder.Services`'e neden artık ekleme yapamayız (tahmin)?
3. Scalar sayfası geldi mi?

## D2: Açılış: veritabanı nasıl kuruluyor? (20 dk)

**Amaç:** `NeNerede0`'ın koddan oluştuğunu görmek.

Önce SSMS'te `NeNerede0` veritabanı **var mı** bak (D1'de oluşmuş olmalı; yoksa şimdi bu adımda oluşturacağız). **Silip baştan görmek istersen:** SSMS → `NeNerede0` → sağ tık → Delete (Close existing connections işaretli) → uygulamayı durdur.

| Dosya | Satır | Ne |
|---|---|---|
| `NeNerede.Infrastructure\DependencyInjection.cs` | 27 | bağlantı dizesi okunuyor |
| `NeNerede.Infrastructure\DependencyInjection.cs` | 35 | `DatabaseName.Apply` |
| `NeNerede.Infrastructure\Persistence\DatabaseInitializer.cs` | 29 | `MigrateAsync` |
| `NeNerede.Infrastructure\Persistence\DatabaseInitializer.cs` | 30 | `SeedReferenceDataAsync` |
| `NeNerede.Infrastructure\Persistence\DatabaseInitializer.cs` | 34 | `SeedDemoShopsAsync` |

1. Breakpoint'leri koy ve **F5**.
2. Satır 35'te **F10**'dan önce `connectionString`'e bak, F10'dan sonra tekrar bak. Neyin değiştiğini gör (yalnız `Database=` / `Initial Catalog` kısmına bak, şifreyi paylaşma).
3. Satır 29'da **F10**'dan önce SSMS'i yenile: `NeNerede0` var mı? **F10** yap, bekle, SSMS'i yenile: tablolar oluştu mu?
4. Satır 30 ve 34'te de aynısını yap, şu sorguyu SSMS'te çalıştır:

```sql
SELECT (SELECT COUNT(*) FROM Cities)     AS Iller,
       (SELECT COUNT(*) FROM Districts)  AS Ilceler,
       (SELECT COUNT(*) FROM Categories) AS Kategoriler,
       (SELECT COUNT(*) FROM Shops)      AS Dukkanlar;
SELECT * FROM __EFMigrationsHistory;
```

Beklenen: 81, 975, 10, 3 ve migration tablosunda 1 satır (`InitialCreate`).

**Bana yaz:**
1. Satır 35'in öncesi/sonrası bağlantı dizesinde ne değişti?
2. `MigrateAsync` bitince SSMS'te hangi 5 tablo var?
3. İlçe sayısı 975 çıktı mı?
4. `Seed...` metotları ikinci çalıştırmada (uygulamayı durdurup yeniden F5) neden tekrar veri eklemez? (İpucu: `DatabaseSeeder.cs` içinde `AnyAsync`.)

## D3: GET /api/v1/cities: en basit uç (15 dk)

**Amaç:** "Controller → Service → Specification → Repository → SQL" zincirini görmek.

| Dosya | Satır |
|---|---|
| `Controllers\CitiesController.cs` | 18 |
| `Application\Locations\LocationService.cs` | 34 |
| `Application\Locations\Specifications\CitiesOrderedSpec.cs` | 18 |

1. Üç breakpoint koy, F5. Scalar'da **Cities → Send** (veya tarayıcıda `http://localhost:5100/api/v1/cities`).
2. Satır 18'de dur. **Call Stack** penceresine bak: kim kimi çağırmış?
3. `locations` değişkenine fareyle gel: arayüz mü, sınıf mı? Altında ne yazıyor?
4. **F11** ile `LocationService`'e gir (34). `cities` ne? (`IReadRepository<City>`; altında `EfRepository`.)
5. **F10** yaparken `CitiesOrderedSpec` yapıcısının (18) çalıştığını gör: sorgu **burada tanımlanıyor**, SQL değil.
6. Sonucu Scalar'da gör: 81 kayıt, plaka sırasıyla.

**Bana yaz:**
1. Call Stack'te kaç katman gördün, hangileri?
2. `CitiesOrderedSpec` sorguyu çalıştırıyor mu, yoksa tarif mi ediyor?
3. `locations` neden arayüz türünde? (Tahmin.)

## D4: GET /cities/{id}/districts: iki yol (15 dk)

**Amaç:** başarı ve 404 yolunu görmek.

| Dosya | Satır |
|---|---|
| `Controllers\CitiesController.cs` | 26 |
| `Application\Locations\LocationService.cs` | 42 |
| `Application\Locations\LocationService.cs` | 48 |

1. Önce `GET /api/v1/cities` cevabından İstanbul'un `id`'sini bul (plaka 34). `GET /api/v1/cities/{id}/districts`: 39 ilçe gelmeli.
2. Satır 42'de **F10**'dan sonra `city` dolu mu? Satır 48'e gelir mi?
3. Şimdi `GET /api/v1/cities/9999/districts`: satır 42'den sonra `city` ne? Hangi satıra gider (45), controller'da (27) ne olur?

**Bana yaz:**
1. İstanbul kaç ilçe verdi?
2. 9999 için hangi HTTP kodu döndü, neden boş liste (200) değil?

## D5: GET /categories: Specification'ı yakından gör (10 dk)

| Dosya | Satır |
|---|---|
| `Application\Categories\CategoryService.cs` | 20 (`.Where`) |
| `Application\Categories\CategoryService.cs` | 43 (`ListAsync` gövdesi) |

1. Breakpoint'leri koy. İsteği at. Satır 43'te durur.
2. Önce **F11 YAPMA**, F10 ile geç, sonuca bak.
3. SSMS'te bir kategoriyi pasife al ve tekrar iste:
```sql
UPDATE Categories SET IsActive = 0 WHERE Slug = 'market';
```
Cevapta `Market` var mı? `.Where(c => c.IsActive)` satırı bunu nasıl sağlıyor? Sonra geri al:
```sql
UPDATE Categories SET IsActive = 1 WHERE Slug = 'market';
```

**Bana yaz:** 9 kategori mi 10 mu geldi, neden? Yeni kategoriyi API ile ekleyebiliyor muyuz (cevap D5 sonunda netleşir)?

## D6: GET /shops: sayfalama ve süzgeç (25 dk)

**Amaç:** projenin en kalabalık akışı.

| Dosya | Satır |
|---|---|
| `Controllers\ShopsController.cs` | 28 |
| `Application\Shops\ShopService.cs` | 36 |
| `Application\Shops\ShopService.cs` | 39 |
| `Application\Shops\ShopService.cs` | 40 |
| `Application\Shops\Specifications\PublishedShopsInDistrictSpec.cs` | 60 (süzgeç kuralı) |
| `Application\Shops\Specifications\PublishedShopsInDistrictSpec.cs` | 36 (sayfalama) |

Ümraniye'nin `id`'sini bul: `GET /api/v1/cities/{istanbulId}/districts` içinde `Ümraniye`.

**Senaryo 1:** `GET /api/v1/shops?districtId={umraniyeId}`. 3 demo dükkan gelir. Satır 36'da `page`, `pageSize` ne? Satır 39 ve 40'ta **F10**: `total` ve `items` neler?
**Senaryo 2:** `...&categoryId={berberId}`: 2 berber. `ShopFilters` içinde `categoryId is not null` dalına gir (satır 64-66).
**Senaryo 3:** `...&pageSize=1000`. Satır 37 sonrası `pageSize` ne oldu (50)? Neden?
**Senaryo 4:** `...&pageSize=1&page=2`. Skip kaç? Hangi dükkan gelir?
**Senaryo 5:** `districtId` OLMADAN: `GET /api/v1/shops`. Breakpoint'e girer mi? Hangi kod döner? (Cevap: girmez, 400.)

**Bana yaz:**
1. Senaryo 1'de `total` ve `items.Count`?
2. Senaryo 3'te `pageSize` neye çekildi?
3. Senaryo 5'te neden hiçbir breakpoint'e girmedi?
4. `CountAsync` ile `ListAsync` neden iki ayrı sorgu?

## D7: Birim testlerini debug et (20 dk)

**Amaç:** HTTP olmadan aynı mantığı görmek.

**Test → Test Explorer** penceresini aç. Bir testin üstüne sağ tık → **Debug**.

| Test | Dosya:satır | Neye bak |
|---|---|---|
| `From_converts_turkish_text_to_url_friendly_slug` | `SlugTests.cs:12` | `Slug.From` içinde harf harf ilerle (F11) |
| `Count_spec_keeps_only_published_shops_of_the_district` | `ShopSpecificationTests.cs:47` | Specification nasıl bellekteki listeye uygulanıyor (`Evaluate`) |
| `Returns_items_and_total_from_the_repository` | `ShopServiceTests.cs:30` | Repository **sahte** (NSubstitute): hiç veritabanı yok |
| `Normalizes_page_and_page_size` | `ShopServiceTests.cs:45` | Sayfa sınırı hesabı |

**Bana yaz:**
1. `Slug.From("İnegöl Köftecisi")` içinde `İ` hangi harfe dönüştü, hangi satırda?
2. `ShopServiceTests`'te `_repository` gerçek mi sahte mi? Veritabanı kullanılıyor mu?

## D8: Kendini sına (debug0 bitiş ölçütü)

Cevaplayabiliyorsan debug0 bitti, **debug1 (backend1: kimlik)** başlar:

1. `Program.cs`'in iki aşamasını ve `Build()`'in ne yaptığını anlat.
2. `NeNerede0` veritabanı hangi satırda oluşuyor? Tablolar C# sınıflarından mı geliyor, SSMS'te mi yazıldı?
3. `GET /api/v1/cities`'in yolunu dosya adlarıyla say (Controller'dan SQL'e).
4. Specification nedir, neden metot değil sınıf?
5. `districtId` olmayan `/shops` isteği neden controller'a girmeden 400 oluyor?
6. Yeni bir kategori eklemek için şu an ne yaparsın? (Cevap: SSMS'ten `INSERT`; API ucu yok, yönetici sürümünde gelecek.)
7. Slug nedir ve bu sürümde nerede kullanılıyor? (`Category.Create`, demo dükkanlar.)

---

## Sonraki

`debug1` → `backend1`: kayıt, giriş, JWT, refresh token, roller. Aynı yöntem: önce harita, sonra adım adım debug.
