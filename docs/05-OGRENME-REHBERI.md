# 05 – Öğrenme Rehberi: bu projeyi anlamak, yazabilmek, anlatabilmek

Amaç ezber değil. Her şey için üç soruyu cevaplayabilmek: **Bu ne? Neden var? Silersem ne bozulur?**

Bu rehber `backend2` üzerinden gider (satır numaraları 01.12.2026 tarihli haline göre; kod değişirse metot adlarına bak). Kodu rehberle birlikte, **debugger ile adım adım** gezeceksin. Okumak yetmez, çalışırken görmek öğretir.

İçindekiler:

1. Önce büyük resim (5 dakikalık özet)
2. Sorduğun sorular: tek tek cevap
3. Proje proje tur: ne işe yarıyor, neden ayrı
4. "Bir dükkan açıyoruz": kodda sırayla ne oluyor
5. Debug laboratuvarı (Visual Studio ile, adım adım)
6. Neden bu teknolojiler? (kararlar)
7. Yönetici (Admin) ve il / ilçe / kategori ekleme: şu an durum
8. Kendi başına yapacağın alıştırmalar
9. Başkasına nasıl anlatılır (1 dk, 5 dk, mülakat soruları)
10. Kendini sına

---

## 1. Büyük resim

NeNerede'nin sunucusu bir **Web API**. Mobil uygulama ve web sitesi ona HTTP isteği atar, o veritabanına bakıp **JSON** döner. Ekran yok, yalnızca veri var.

```
Telefon (React Native)  ──HTTP + JSON──►  API (.NET)  ──SQL──►  SQL Server
   "dükkan aç" der                      kuralları uygular        veriyi saklar
```

Kodu dört projeye bölmemizin tek nedeni: **her şeyin kendi yeri olsun, biri değişince diğeri bozulmasın.**

| Proje | Tek cümleyle | Gerçek hayat benzetmesi |
|---|---|---|
| **Domain** | İş kavramları: Dükkan, İl, Kategori, Rol | Sözlük: "dükkan nedir, taslak ne demek" |
| **Application** | İş kuralları ve "ne yapılacak": dükkan açma, giriş yapma | Müdür: kuralları bilir, depoya girmez |
| **Infrastructure** | Dış dünya: SQL Server, Identity, JWT | Depo ve muhasebe: işi gerçekten yapan altyapı |
| **Api** | HTTP kapısı: gelen isteği alıp doğru yere yönlendirir | Resepsiyon |

En önemli kural: **Domain hiçbir şeyi bilmez. Application yalnızca Domain'i bilir. Infrastructure ve Api dışarıyı bilir.** Bunun faydası: veritabanını değiştirsek (SQL Server → başkası) yalnız Infrastructure değişir. Testte veritabanı yerine sahte kullanabiliriz.

---

## 2. Sorduğun sorular

### Slug nedir?
Bir şeyin **adres için güvenli kısa adı**. "Ümraniye Berberi" yazı olarak adres çubuğuna yakışmaz (boşluk, Türkçe harf). Slug onu `umraniye-berberi` yapar. Kullanımı (örnek, alan adı henüz yok): `https://ornek-alanadi.com/umraniye-berberi`. QR koda bu adres basılır. Bugün API'de karşılığı `GET /api/v1/shops/umraniye-berberi`.
Kurallar: küçük harf, `ı→i ö→o ü→u ş→s ç→c ğ→g`, harf-rakam dışı `-`.
Neden `id` değil slug? Okunur, tahmin edilemez sıra numarası sızdırmaz, aramada işe yarar.
Neden **benzersiz**? İki dükkan aynı adrese açılamaz: aynı ad varsa `-2`, `-3`.
Neden **değişmez**? Adres QR koda basıldı, ad değişince eski kod kırılmasın.
Kodda: `Slug.cs` (`From`, `BaseFor`, `Unique`), testleri `SlugTests.cs` ve `SlugUniqueTests.cs`.

### Çözüm (solution) nedir? `NeNerede.slnx`
Birden çok projeyi bir arada açıp derlemek için bir **klasör listesi**. `.slnx` yeni biçimi (XML). İçinde "şu 5 proje bu çözümün parçası" yazar. Visual Studio bu dosyayı açar.

### Neden `src` klasörü? Neden `tests` ayrı?
Gelenek (convention). `src/` = ürünün kodu, `tests/` = testleri. Faydası: derleme ve yayın araçları "yalnız `src` yayınlanır, `tests` yayına girmez" diyebilir. Yeni biri klasörü açınca ne nerede hemen bilir. Zorunlu değil, ama .NET dünyasında standart; eShopOnWeb de böyle.

### `NeNerede.Api.csproj` başındaki `Microsoft.NET.Sdk.Web` ne?
`.csproj` = bir projenin **tarifi**. `Sdk=...` "bu projeyi hangi araç takımıyla derleyeceksin" demek.
- `Microsoft.NET.Sdk`: sıradan proje. Derlenince bir **kütüphane** (`.dll`) olur, tek başına çalışmaz. Domain, Application, Infrastructure böyle.
- `Microsoft.NET.Sdk.Web`: web uygulaması takımı. ASP.NET Core'u (Kestrel web sunucusu, controller'lar, yapılandırma) ekler ve bir **çalışan uygulama** (`.exe`) üretir. Yalnız Api böyle.

### `UserSecretsId` ne oluyor?
Gizli bilgiyi (veritabanı şifresi) **proje klasörünün dışında** tutmak için bir kimlik numarası. Proje dosyasında şu yazıyor:

```xml
<UserSecretsId>e42db098-74a5-40db-b1f9-825502152562</UserSecretsId>
```

`dotnet user-secrets set ...` dediğinde bilgi şu dosyaya yazılır (kullanıcı profilinde):

```
%APPDATA%\Microsoft\UserSecrets\e42db098-74a5-40db-b1f9-825502152562\secrets.json
```

Uygulama Development ortamında açılırken bu dosyayı **ayar kaynağı** olarak okur (`appsettings.json`'un üstüne biner). Faydası: şifre proje klasöründe durmadığı için yanlışlıkla GitHub'a gitmez. Üç sürüm klasöründe aynı ID olduğu için bilgiyi bir kez girmen yetti. Canlıda bu dosya yoktur; ortam değişkeni kullanılır (`ConnectionStrings__Default`).
Görmek için: `dotnet user-secrets list --project src/NeNerede.Api` (şifre görünür, ekran paylaşırken dikkat).

### Api'nin `ProjectReference` satırları: Application ve Infrastructure
```xml
<ProjectReference Include="..\NeNerede.Application\..." />
<ProjectReference Include="..\NeNerede.Infrastructure\..." />
```
"Bu projeyi derlerken şu projeleri de kullanabilirsin" demek. Api, Application'daki servisleri (`IShopService`) çağırır. Infrastructure'ı **sadece başlangıçta** `AddInfrastructure()` demek için bilir. Domain'e doğrudan referans yok çünkü Application üzerinden zaten geliyor.
Ters yön yasak: Application, Api'yi veya Infrastructure'ı referans **alamaz**. Derleyici izin vermez, bu yüzden katman kuralı bozulamaz.

### Api'ye yüklenen paketler (`PackageReference`)
Paket = başkasının yazdığı hazır kod (NuGet'ten iner). Sürümleri `Directory.Packages.props`'ta tek yerde tutarız.

| Paket | Ne için |
|---|---|
| `Microsoft.AspNetCore.Authentication.JwtBearer` | Gelen `Authorization: Bearer ...` başlığındaki token'ı doğrular (imza, süre). `[Authorize]`'ın çalışması bunun sayesinde |
| `Microsoft.AspNetCore.OpenApi` | API'nin makine okunur tarifini (hangi uç, hangi alan) üretir |
| `Scalar.AspNetCore` | O tariften tarayıcıda deneme sayfası yapar (`/scalar/v1`) |
| `Microsoft.EntityFrameworkCore.Design` | `dotnet ef migrations add` komutunun çalışması için. `PrivateAssets=all`: yalnız geliştirme aracı, bu paketi başka projeye taşıma, canlıya girme |

### `Common/ResultExtensions.cs` ne işe yarıyor?
Application katmanı HTTP bilmez. "Dükkan bulunamadı" dediğinde `ErrorKind.NotFound` döner. Birisi bunu **HTTP cevabına** çevirmeli: 404 ve `{ "code": "shop_not_found" }`. `ToProblem` o çevirmen:

| ErrorKind | HTTP |
|---|---|
| Validation | 400 |
| Unauthorized | 401 |
| Forbidden | 403 |
| NotFound | 404 |
| Conflict | 409 |
| Locked | 423 |

Bu bir **extension method**: `this ControllerBase controller` yazdığı için controller içinde `this.ToProblem(error)` diye çağrılır, sanki controller'ın kendi metoduymuş gibi.

### `Result<T>` neden var, istisna (exception) yetmez mi?
"E-posta zaten kayıtlı" bir **hata değil, beklenen bir durum**. İstisna fırlatmak yavaş ve akışı okumayı zorlaştırır. `Result<T>` "ya değer ya hata" taşıyan bir kutu: `if (result.IsSuccess) ... else ...`. İstisnayı gerçekten beklenmeyen durumlara (veritabanı çöktü) bırakırız.

### Bağımlılık enjeksiyonu (DI) nedir? Her yerde `AddScoped` görüyorum
Bir sınıf ihtiyacı olan nesneyi **kendisi yaratmaz**, yapıcısında ister:

```csharp
public sealed class OwnerShopService(IRepository<Shop> shops, ...)   // "bana bir repository ver"
```

`Program.cs` açılırken "`IRepository<>` istenirse `EfRepository<>` ver" diye kaydeder (`DependencyInjection.cs`). Çalışırken .NET nesneleri kendisi yaratıp verir.
Faydası: testte gerçek yerine sahte verebiliriz. `Scoped` = her HTTP isteği için bir tane.

### Controller, DTO, Request/Response nedir?
- **Controller**: bir URL'ye gelen isteği karşılayan sınıf. `[Route]` hangi adres, `[HttpPost]` hangi metot.
- **Request/Response kayıtları** (`ShopDetailsRequest`, `OwnerShopResponse`): dışarıyla konuşurken kullanılan **şekil**. Veritabanı sınıfı (`Shop`) doğrudan dışarı verilmez: içinde dışarıya gitmemesi gereken alanlar olabilir ve veritabanı değişince API bozulmasın.

### `async`, `await`, `CancellationToken`
Veritabanı beklerken iş parçacığı boşa beklemesin, başka isteğe baksın diye. `await` "bu bitene kadar burada bekle ama sunucuyu kilitleme". `CancellationToken` "istemci vazgeçti, işi bırak". Debugger'da `await` satırında F10 ile ilerlersen normal sırayla gider, endişe etme.

### EF Core, migration, DbContext
- **EF Core**: C# sınıfından SQL üreten kütüphane (ORM). `shop.Name = "x"` yazıp kaydedince `UPDATE` SQL'ini o yazar.
- **DbContext** (`AppDbContext`): veritabanıyla konuşan nesne; her tablo bir `DbSet`.
- **Migration**: şemanın sürüm geçmişi. Modeli değiştirince `migrations add` ile "şu tabloyu şöyle değiştir" betiği üretilir. Uygulama açılışta bekleyenleri uygular. Git'teki commit gibi düşün ama veritabanı için.
- **Code-first**: önce C# sınıfı, tabloyu ondan üretiriz (tersi: veritabanı-first).

### Repository + Specification
Eski bilgi: [04-KATMAN-SABLONU.md](04-KATMAN-SABLONU.md) ve [ADR-004](adr/004-repository-specification.md). Kısaca: **sorgu bir sınıf** (`PublishedShopsInDistrictSpec`), **veriyi getiren tek ve genel** (`EfRepository<T>`). Yeni sorgu = yeni küçük sınıf, repository büyümez. Test: sorguyu bellekte çalıştırıp doğrularız.

### Identity, JWT, refresh token
- **Identity**: Microsoft'un kullanıcı/şifre/rol kütüphanesi. Şifreyi **düz saklamaz**, hash'ler.
- **JWT (access token)**: imzalı kimlik kartı. İçinde "kullanıcı 42, rolü Owner, şu saate kadar geçerli" yazar. Sunucu imzayı doğrulayınca **veritabanına bakmadan** kim olduğunu bilir. 15 dakika yaşar (çalınırsa zarar sınırlı).
- **Refresh token**: yeni kimlik kartı alma bileti. 30 gün, tek kullanımlık. Kullanılınca yenisi verilir. Biri eskisini tekrar denerse "çalınmış" sayılır, tüm oturumlar kapanır.

---

## 3. Proje proje tur

### Klasör ağacı ve neden öyle

```
NeNerede/backend2/
├─ NeNerede.slnx                     çözüm
├─ Directory.Build.props             tüm projeler için ortak: net10.0, Nullable
├─ Directory.Packages.props          paket sürümleri tek yerde
├─ dotnet-tools.json                 dotnet-ef aracı
├─ src/
│  ├─ NeNerede.Domain/
│  ├─ NeNerede.Application/
│  ├─ NeNerede.Infrastructure/
│  └─ NeNerede.Api/
├─ tests/NeNerede.UnitTests/
└─ scripts/smoke-test.ps1
```

### Domain: "Dükkan nedir?"
Bağımlılık yok. Sadece sınıflar ve kurallar.

| Dosya | Anlatılacak şey |
|---|---|
| `Shops/Shop.cs` | `Status` ve `IsDeleted` **private set**: dışarıdan `shop.Status = Published` yazılamaz, yalnız `Publish()`, `Unpublish()`, `Suspend()`, `SoftDelete()` metotlarıyla değişir. Kural dükkanın kendisinde durur, her yere dağılmaz |
| `Shops/ShopWorkingHour.cs` | Bir günün saati. Dükkanın parçası |
| `Shops/ShopStatus.cs` | Draft / Published / Suspended |
| `Common/Slug.cs` | Yukarıda anlattık |
| `Common/BaseEntity.cs` | Her varlıkta `Id`. `IAggregateRoot`: "repository ile yönetilen ana varlık" etiketi |
| `Users/Roles.cs` | `"Customer"`, `"Owner"`, `"Admin"` sabitleri. Yazım hatası olmasın diye metin yerine sabit |
| `Locations/`, `Categories/` | İl, ilçe, kategori |

### Application: "Dükkan nasıl açılır, kim açabilir?"
Domain'i kullanır, veri için **arayüz** tanımlar.

| Klasör | İçerik |
|---|---|
| `Abstractions/IRepository.cs` | "Veriyi böyle getiririm" sözleşmesi. Gerçeği Infrastructure'da |
| `Shops/Management/OwnerShopService.cs` | Esnafın bütün işleri. **Projenin en öğretici dosyası** |
| `Shops/ShopService.cs` | Müşterinin gördüğü liste ve sayfa |
| `Shops/Specifications/` | Sorgu sınıfları (`ShopOfOwnerSpec`: sahiplik kontrolü burada) |
| `Auth/` | `IAuthService` sözleşmesi ve istek/cevap kayıtları |
| `Common/Result.cs` | Başarı veya hata kutusu |

### Infrastructure: "İş gerçekten nasıl yapılıyor?"
Application'ın sözleşmelerini **gerçekleştirir**.

| Klasör | İçerik |
|---|---|
| `Persistence/AppDbContext.cs` | EF Core'un veritabanı nesnesi, tüm tablolar |
| `Persistence/EfRepository.cs` | Sözleşmenin gerçeği. 3 satır: işi Ardalis kütüphanesi yapıyor |
| `Persistence/Configurations/` | Tablo kuralları: sütun uzunluğu, benzersiz indeks, silme davranışı |
| `Persistence/Migrations/` | Şema geçmişi. **Elle düzenlenmez**, araç üretir |
| `Persistence/DatabaseInitializer.cs` | Açılışta: veritabanı yoksa oluştur, migration'ları uygula, başlangıç verisi ekle |
| `Persistence/Seed/` | `cities.json` (81 il + ilçe), kategori listesi, demo dükkanlar |
| `Identity/AuthService.cs` | Kayıt, giriş, yenileme, çıkış |
| `Identity/TokenService.cs` | JWT üretme, refresh token üretme ve özetleme |
| `Identity/IdentitySetup.cs` | Şifre kuralları, kilit, rollerin ilk kurulumu |

### Api: "Kapı"
Mantık yok, **çeviri** var: HTTP → servis çağrısı → HTTP cevabı.

| Dosya | İçerik |
|---|---|
| `Program.cs` | Uygulamanın giriş noktası. Servisleri kaydeder, ara katmanları sıralar |
| `Controllers/*` | URL'ler |
| `Common/ResultExtensions.cs` | Hata → HTTP kodu |
| `appsettings*.json` | Ayarlar |
| `Properties/launchSettings.json` | F5'te hangi adres ve ortam kullanılsın |

**Altın kural:** Controller'da iş kuralı yazılmaz. Controller ince, servis kalın.

### Tests
- `SlugTests`, `SlugUniqueTests`: saf mantık, veritabanı yok.
- `ShopSpecificationTests`: sorgu sınıfını bellekteki listeye uygular.
- `ShopServiceTests`: sahte repository (NSubstitute) ile servis.
- `Auth/` ve `Shops/`: gerçek servisleri **bellek veritabanı** üzerinde çalıştırır. Hızlı, ama sahte değil.
- `scripts/smoke-test.ps1`: çalışan API'ye gerçek HTTP atar. Birim testlerin yakalayamadığını yakalar (`[property: Required]` hatası böyle bulundu).

---

## 4. "Bir dükkan açıyoruz": sıralı yolculuk

Senaryo: Ahmet esnaf hesabı açmış, giriş yapmış. Şimdi dükkanını ekliyor.

**İstek:** `POST /api/v1/owner/shops`, başlık `Authorization: Bearer <token>`, gövde:

```json
{ "name": "Ahmet Berber", "categoryId": 1, "districtId": 123,
  "description": "...", "address": "...", "phone": "05321234567", "whatsAppNumber": null }
```

| # | Nerede | Ne oluyor | Neden |
|---|---|---|---|
| 1 | Kestrel (web sunucusu) | İstek alınır, ara katmanlar sırayla çalışır: hız sınırı, kimlik doğrulama, yetkilendirme (`Program.cs:69` civarı) | Controller'a varmadan önce güvenlik |
| 2 | `JwtBearer` | Token'ın imzası, süresi, issuer/audience'ı doğrulanır. Geçerliyse `User` nesnesi doldurulur (`sub`, `role` ...) | Kim olduğunu bilmek |
| 3 | `[Authorize(Roles = "Owner")]` (`OwnerShopsController.cs:16`) | Token'da `role = Owner` var mı? Yoksa 403 | Müşteri esnaf ucuna giremesin |
| 4 | Model bağlama (ASP.NET) | JSON → `ShopDetailsRequest`. `[Required]`, `[Range]`, telefon deseni kontrol edilir. Hata varsa 400, **controller'a girilmez** | Kötü veriyi kapıda durdur |
| 5 | `OwnerShopsController.Create` (`:32`) | `OwnerId` = token'daki `sub`. **Gövdeden alınmaz** | Başkası adına dükkan açılamasın |
| 6 | `OwnerShopService.CreateAsync` (`:46`) | Servis başlar | İş kuralları burada |
| 7 | `ValidateReferencesAsync` (`:221`) | Kategori var mı ve aktif mi? İlçe var mı? Değilse `Error` | Olmayan kategoriye dükkan açılamaz |
| 8 | `Slug.BaseFor` (`Slug.cs:46`), `SlugsLikeSpec` (`OwnerShopSpecs.cs:42`) | "ahmet-berber" ile başlayan tüm slug'lar çekilir (silinmişler dahil) | Çakışmayı bilmek için |
| 9 | `Slug.Unique` (`Slug.cs:64`) | `ahmet-berber` boşsa onu, doluysa `ahmet-berber-2` ... verir | Benzersiz adres |
| 10 | `new Shop {...}` + `UpdateDetails` (`Shop.cs:37`) | Dükkan nesnesi kurulur. İl, ilçeden alınır. `Status` kendiliğinden `Draft` | Taslak başlar |
| 11 | `shops.AddAsync(shop)` (`:70`) → `EfRepository` → `AppDbContext` → SQL Server | `INSERT INTO Shops ...` çalışır, `Id` atanır | Kalıcı kayıt |
| 12 | `ToResponse(shop)` (`:75`) | `Shop` → `OwnerShopResponse` | Dışarıya yalnız gereken alanlar |
| 13 | Controller | `result.IsSuccess` ise 201 Created + `Location` başlığı, değilse `this.ToProblem(...)` | Doğru HTTP kodu |
| 14 | Kestrel | JSON'a çevrilip telefona gönderilir | |

Önemli gözlem: **Adım 5-13 arasında SQL'e ilk kez 7. adımda dokunuluyor.** Kurallar (kategori geçerli mi) veritabanı ve HTTP'den bağımsız servis içinde.

### Aynı senaryoda hata yolu
"Olmayan kategori" gönderirsek: 7. adımda `Error("category_invalid", ..., Validation)` döner → servis hemen çıkar → controller `ToProblem` → 400 ve `{"code": "category_invalid"}`. SQL'e `INSERT` hiç gitmez.

### Başkasının dükkanını değiştirmeye çalışırsak
`PUT /api/v1/owner/shops/55` (dükkan 55 başkasının). Servis `ShopOfOwnerSpec(55, benimId)` ile arar: `Where Id == 55 VE OwnerId == benimId`. Hiç sonuç gelmez → `shop_not_found` → 404. Sorgu **zaten sahibi süzdüğü** için başkasının verisi belleğe bile gelmedi.

---

## 5. Debug laboratuvarı (Visual Studio)

Bilgisayarında **Visual Studio 2026 Community** kurulu. Debugger ile koda "yavaşlatılmış film" gibi bakarsın.

### Hazırlık (bir kez)
1. Visual Studio'yu aç → **Open a project or solution** → `C:\Users\Meyer\Desktop\MMCClaude\NeNerede\backend2\NeNerede.slnx`.
2. Sağdaki **Solution Explorer**'da `NeNerede.Api`'ye sağ tık → **Set as Startup Project**.
3. Üstte başlat düğmesinin yanındaki açılır listede **http** profilini seç.
4. **F5**: uygulama debugger ile açılır, tarayıcıda Scalar sayfası gelir (`http://localhost:5100/scalar/v1`).
5. Bağlantı dizesini sen `user-secrets`'a girmiştin; Visual Studio senin kullanıcın olarak çalıştığı için görür.

Kısayollar: **F9** breakpoint koy/kaldır, **F5** devam, **F10** bir satır (içine girmeden), **F11** metodun içine gir, **Shift+F11** metottan çık, **Shift+F5** durdur. Alt pencereler: **Locals/Autos** (değişkenler), **Call Stack** (kim kimi çağırdı), **Watch** (kendi ifaden). Değişkenin üstüne fareyle gel, değeri görürsün.

### Lab 0: uygulama nasıl ayağa kalkıyor?
Breakpoint'ler: `Program.cs` satır 13 (`AddInfrastructure`), `Infrastructure/DependencyInjection.cs` satır 23, `DatabaseInitializer.cs` satır 25 (`MigrateAsync`). F5 ile başlat, F10/F11 ile gez.
Görecekler: bağlantı dizesi `configuration` içinden nereden geliyor? (`Locals`'a bak.) `MigrateAsync` satırı bitince veritabanı hazır. SSMS'te `__EFMigrationsHistory` tablosuna bak: üç migration kayıtlı.

### Lab 1: en basit uç, `GET /api/v1/cities`
Breakpoint: `CitiesController.List`, `LocationService.ListCitiesAsync`, `CitiesOrderedSpec` yapıcısı.
Scalar'da **Cities** → Send. Duraklayınca **F11** ile servise, oradan `EfRepository`'ye inmeyi dene (Ardalis'in kodu görünmeyebilir, normal; **F10** ile geç).
Görecek: `locations` nesnesi ne? (Locals → arayüz, altında `EfRepository`.) Cevap listesi nereden geliyor?

### Lab 2: kayıt, `POST /api/v1/auth/register`
Breakpoint: `AuthController.Register`, `AuthService.RegisterAsync` ilk satırı, `TokenService.CreateAccessToken`.
Scalar gövdesi: `{ "email": "ahmet@example.com", "password": "Sifre1234", "fullName": "Ahmet", "role": "Owner" }`.
Görecek: `Roles.SelfService.Contains(...)` kontrolü; `UserManager.CreateAsync` şifreyi nasıl işliyor (veritabanında `PasswordHash` sütununa bak, düz şifre yok); dönen `accessToken`'ın içini **kendi bilgisayarında** aç (token'ı internetteki sitelere yapıştırma alışkanlığı edinme):

```powershell
$t = "<accessToken>"; $p = $t.Split('.')[1].Replace('-','+').Replace('_','/'); $p += '=' * ((4 - $p.Length % 4) % 4)
[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($p))
```

`sub` (kullanıcı kimliği), `role`, `exp` (bitiş, saniye cinsinden zaman damgası) alanlarını gör. Token şifreli değil **imzalıdır**: içi okunur ama değiştirilemez.

### Lab 3: giriş ve token'ı kullanma
`POST /api/v1/auth/login` → `accessToken`'ı kopyala. Scalar'da `GET /api/v1/me` için **Auth → Bearer** alanına yapıştır. Breakpoint: `MeController.Get`. `User.FindFirstValue("sub")` ne veriyor? Token'ı **bozarak** (bir harfini sil) dene: 401, controller'a hiç girilmez.

### Lab 4: dükkan aç, bölüm 4'ün canlı hali
Esnaf token'ıyla `POST /api/v1/owner/shops`. Breakpoint'ler (hepsi tek seferde):

| Dosya | Satır |
|---|---|
| `OwnerShopsController.cs` | 34 |
| `OwnerShopService.cs` | 49, 58, 64, 70, 75 |
| `Slug.cs` | 64 |

Gövde için `categoryId` ve `districtId`'yi `GET /categories` ve `GET /cities` cevaplarından (İstanbul'un `id`'sini bul) sonra `GET /cities/{id}/districts` cevabından al.
Satır 58'de `taken` boştur. İşlem bitince **aynı isteği bir daha** gönder: şimdi `taken` içinde `ahmet-berber` var, `Slug.Unique` döngüye girer, `ahmet-berber-2` çıkar. Satır 70'ten sonra SSMS'te `SELECT * FROM Shops` çalıştır.

### Lab 5: başkasının dükkanı
İkinci bir Owner hesabı aç, token'ını al. `GET /api/v1/owner/shops/{birinci esnafın dükkan id'si}` gönder. Breakpoint: `OwnerShopService.cs` satır 86 (`GetAsync`). `ShopOfOwnerSpec` neden sonuç getirmedi? `shop` değişkeni `null`. Sonra ilk esnafın token'ıyla aynı isteği at: bulunur.

### Lab 6: birim testi debug etmek (en hızlısı)
HTTP, token, veritabanı olmadan aynı mantığı izleyebilirsin. **Test → Test Explorer**. `OwnerShopServiceTests.Same_name_gets_a_numbered_slug` üstüne sağ tık → **Debug**. Breakpoint `OwnerShopService.cs:64`. Aynı kod, saniyeler içinde. Önce bunu yapmak ve sonra HTTP'ye geçmek kolaydır.

### Lab 7: çalışma saatleri
`PUT /api/v1/owner/shops/{id}/working-hours`. Breakpoint `SetWorkingHoursAsync` içindeki `foreach`. İlk istekte `row is null` olup ekleniyor, ikincisinde var olan satır **güncelleniyor** (neden sil-ekle değil, `YENIDEN-KURULUM.md` §8).

---

## 6. Neden bu teknolojiler?

| Karar | Seçilen | Neden (kısa) | Ayrıntı |
|---|---|---|---|
| Dil / çatı | C# / .NET 10 (LTS) | Hedefin .NET geliştiriciliği, uzun destek | 02-MIMARI |
| Veritabanı | SQL Server | Elinde var, iş yerinde kullanılıyor, EF Core desteği güçlü | ADR-001 |
| Veri erişimi | Repository + Specification | Sorgular sınıf, testi kolay, repository şişmez | ADR-004 |
| Kimlik | Identity + JWT + refresh | Mobil uygulama için çerez uygun değil, tam kontrol | ADR-005 |
| Sahiplik | Sorguda sahip filtresi, 404 | Başkasının verisi sızmaz | ADR-006 |
| Mobil | React Native + Expo | Tek kod tabanı, iOS + Android | 02-MIMARI |
| Abonelik ödemesi | Web'de | Mağaza komisyonundan kaçınmak | ADR-003 |
| Sürüm klasörleri | backend0, 1, 2 | Her adım dondurulur, öğrenme izi kalır | SURUMLER.md |

**Her teknoloji için kendine sor:** "Alternatifi neydi, neden onu seçmedik?" Cevabı ADR'lerde. Mülakatta en çok bu sorulur.

---

## 7. Yönetici (Admin) ve il / ilçe / kategori ekleme

**Dürüst durum: şu an yok.**

- `Admin` rolü **var** (`Roles.cs`) ve isteğe bağlı olarak ilk açılışta bir admin hesabı oluşuyor (`Seed:AdminEmail`, `Seed:AdminPassword`). Ama **hiçbir uç `Admin` ister**, yani admin hesabı şu an hiçbir şey yapamaz.
- İl, ilçe, kategori **yalnızca açılış tohumundan** gelir: 81 il ve ilçeleri `cities.json`'dan, 10 kategori `DatabaseSeeder.cs` içindeki listeden. Tohum yalnızca **tablo boşken** çalışır. Yani `cities.json`'a yeni ilçe yazarsan mevcut veritabanına **eklenmez**.
- Şu an yeni kategori/ilçe eklemek için: SQL ile elle `INSERT`, ya da kodda ek tohum yazıp yeni migration. İkisi de esnaf/yönetici için kullanışlı değil.
- Dükkan durdurma (`Suspend`) domain'de var ama çağıran uç yok.

Gerçek hayatta durum:

| Veri | Ne sıklıkla değişir | Nasıl yönetmeli |
|---|---|---|
| İl | Neredeyse hiç (81) | Tohum yeterli, nadiren elle |
| İlçe | Seyrek (yeni ilçe kurulur, ad değişir) | Admin ucu: ekle, yeniden adlandır |
| Kategori | **Sık** (iş modeli büyüdükçe) | Admin ucu: ekle, düzenle, **pasife al** (silme değil, çünkü dükkanlar kullanıyor) |
| Dükkan | Sürekli | Admin: listele, durdur, aç |

Önerilen sürüm (**backend3: yönetici**), `[Authorize(Roles = "Admin")]` ile:

- Kategoriler: listele (pasifler dahil), ekle, düzenle, aktif/pasif.
- İller ve ilçeler: ilçe ekle, ad değiştir; il ekle (nadir).
- Dükkanlar: tümünü listele, durdur, yeniden aç.
- Tohum kuralı: tohum "varsa atla" yerine "eksik olanı ekle" olmalı.
- Testler: Admin dışındakiler 403.

Bu sürümü **birlikte, öğretici modda** yazabiliriz: ben her adımı açıklarım, sen kendi elinle yazarsın veya yazdığımı debugger ile izlersin (aşağıda alıştırma 4).

---

## 8. Alıştırmalar (kendi başına)

Küçükten büyüğe. Her biri bir kavramı oturtur.

1. **Oku-tahmin et.** `Slug.From("  Çiğ Köfte & Lahmacun  ")` ne döner? Önce tahmin et, sonra `SlugTests`'e yeni bir `InlineData` satırı olarak ekleyip test et.
2. **Doğrulama nerede?** "Ad 1 karakterse reddedilir" kuralı `ShopDetailsRequest` üzerindeki `[StringLength]` ile çalışıyor. Bu kural neden `OwnerShopServiceTests` içinde test **edilemez**, ama `smoke-test.ps1` içinde edilir? (İpucu: bölüm 4, adım 4.) Sonra `smoke-test.ps1`'e "ad 1 karakter → 400" kontrolü ekle.
3. **Kategori ekle (SQL).** SSMS'te `Categories` tablosuna "Dövmeci" ekle (Name, Slug = `dovmeci`, IsActive = 1). `GET /api/v1/categories` cevabında görünüyor mu?
4. **Admin ucu yaz (birlikte).** `GET /api/v1/admin/categories` ve `POST`. Sıra: Application'da `IAdminCategoryService`, Specification, Api'de controller, test. Kendi başına yazmayı dene, takılırsan sor.
5. **Yeni alan ekle.** `Shop`'a `InstagramHandle` (isteğe bağlı) ekle. Hangi dosyaların değişmesi gerekiyor? (Domain, request/response, configuration, migration, testler.) Listeyi önce yaz, sonra yap.
6. **Bozup yakala.** `ShopOfOwnerSpec`'ten `&& s.OwnerId == ownerId` kısmını geçici sil. Hangi testler kırılıyor? Neden o testler? Sonra geri koy.

---

## 9. Başkasına nasıl anlatılır

### 1 dakikalık özet
"NeNerede, küçük esnaf için QR menü, randevu ve WhatsApp sipariş bağlantısı sunan, önce mobil çalışan bir SaaS. Sunucusu .NET 10 ile yazılmış bir REST API. Dört katmanlı: Domain iş kavramları, Application iş kuralları, Infrastructure SQL Server ve kimlik, Api HTTP kapısı. Sorgular Specification deseniyle yazılıyor. Kimlik için Identity ve kısa ömürlü JWT ile dönen refresh token kullanıyorum. Esnaf yalnız kendi dükkanını yönetebiliyor: sahiplik kontrolü sorgunun içinde. 55 birim testi ve gerçek HTTP ile çalışan uçtan uca bir betik var."

### 5 dakikalık gezinti (ekranda)
1. Çözümü aç, dört projeyi göster, **bağımlılık yönünü** çiz (bölüm 1).
2. "Bir dükkan açılışını izleyelim": Lab 4'ü canlı debug et. Controller → servis → spec → repository → SQL.
3. Sahiplik: Lab 5'i göster: başkasının dükkanı neden 404.
4. Testleri çalıştır, `Same_name_gets_a_numbered_slug`'ı göster.
5. `docs/adr` klasörünü aç: "her kararın gerekçesi yazılı".

### Mülakatta sorulabilecekler (cevabı bölüm 2-6'da)
- Neden katmanlı mimari? Application neden Infrastructure'ı referans almıyor?
- Repository deseni nedir, neden Specification ekledin? DbContext'i doğrudan kullanmanın dezavantajı?
- JWT nasıl çalışır? Access ve refresh token neden ayrı? Çalınan refresh token'a karşı ne yaptın?
- Şifreler nasıl saklanıyor? Hesap kilitleme neden var?
- Başkasının verisine erişimi nasıl engelledin? Neden 403 değil 404?
- `Result<T>` neden, exception ne zaman?
- Bağımlılık enjeksiyonu nedir, `Scoped` ne demek?
- Migration nedir, canlıda nasıl uygularsın? (Şu an açılışta otomatik; canlıda ayrı adım olmalı, bilinçli bir kısıt.)
- Testleri nasıl yazdın? Mock ne zaman, bellek veritabanı ne zaman?
- Bu projede neyi farklı yapardın / bilinen eksikler neler? (SURUM-NOTU "Bilinen eksikler" bölümleri)

---

## 10. Kendini sına

Cevabını yüksek sesle ver. Takıldığın yere geri dön.

1. Slug nedir, neden benzersiz ve neden değişmez?
2. `src` ve `tests` neden ayrı?
3. `Microsoft.NET.Sdk` ile `.Web` farkı?
4. `UserSecretsId` ne, şifre nerede duruyor?
5. Application, Infrastructure'ı neden referans alamaz? Peki Infrastructure, Application'daki arayüzü nasıl gerçekleştirip Api'ye ulaşıyor? (DI)
6. `ToProblem` ne yapar, neden Application'da değil Api'de?
7. Bir `POST /owner/shops` isteğinde ilk SQL sorgusu hangi adımda çalışır?
8. Başkasının dükkanına `PUT` atınca neden 404? Bunu bir `if` ile değil sorguyla yapmanın faydası?
9. Access token çalındı. Ne olur? Refresh token çalındı. Ne olur?
10. Yeni bir kategoriyi şu an nasıl eklersin, neden kullanışsız, çözüm nedir?

İlk beşi kolay gelmiyorsa bölüm 2'ye dön. 6-10 zor geliyorsa Lab 4 ve 5'i tekrar yap.
