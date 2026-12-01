# 08 – Temel kavramlar ve backend0 dosya haritası

Bu belge "yazılımı biliyorum ama bu mimariyi bilmiyorum" diyen biri için yazıldı. Önce fikir, sonra kelimeler, sonra backend0'daki **her dosya**. Debug'a (`backend0/DEBUG0.md`) başlamadan önce bir kez oku, takıldığın kelimeye sonra dönersin.

## 1. Büyük fikir: restoran

| Proje | Restoranda | Ne yapar | Ne bilmez |
|---|---|---|---|
| **Api** | Garson | İsteği alır, servise iletir, cevabı HTTP olarak geri verir | İş kuralını, veritabanını |
| **Application** | Aşçıbaşı | İş kurallarını ve işlemleri yazar ("dükkan aç", "illeri listele"). Dışarıdan neye ihtiyacı olduğunu **arayüz** olarak yazar ("bana veri getiren biri lazım") | SQL Server'ın olduğunu, depocunun kim olduğunu |
| **Domain** | Menünün tanımı | "Dükkan nedir, İl nedir, taslak ne demek" | Hiçbir şeyi, hiçbir projeye bağlı değil |
| **Infrastructure** | Depocu + depo | Veritabanı, kimlik gibi **dış dünya** ile gerçekten konuşur | İş kuralını |

Bağımlılık yönü (kim kimi tanır):

```
Api ──► Application ──► Domain
 │                        ▲
 └────► Infrastructure ───┘   (Infrastructure da Application'ı tanır)
```

- Api → Application + Infrastructure. Infrastructure'ı yalnız `Program.cs` içinde `AddInfrastructure` demek için tanır, controller'lar kullanmaz.
- Application → Domain.
- Infrastructure → Application + Domain.
- Domain → hiçbiri.

Dört ayrı proje şart değil, hepsi tek projede de yazılabilirdi. Bölmenin faydası: **derleyici kuralı bizim yerimize korur.** Domain'e yanlışlıkla `using NeNerede.Infrastructure` yazamazsın, çünkü referansı yok.

`src` kaynak kod demek. `tests` ayrı durur çünkü canlıya yalnız `src` çıkar.

**"Bu kod nereye yazılır?" sorusu:** Web'e özgü (HTTP, URL, JSON) → Api. İş kuralı → Application. "Şey nedir" tanımı → Domain. Dış dünya (veritabanı, e-posta) → Infrastructure.

## 2. Bir isteğin yolu: beş durak

Örnek: mobil uygulama `GET /api/v1/cities` dedi.

1. **Controller** (Api): `CitiesController.List` → "servise sor, 200 ile döndür". Mantık yok.
2. **Service** (Application): `LocationService.ListCitiesAsync` → "illeri istiyorlar, depocuya şu fişi ver".
3. **Specification** (Application): `CitiesOrderedSpec` → "plakaya göre sırala, Id/Ad/Plaka al". **SQL değil**, sorgunun tarifi. Service ve Specification ikisi de Application'da, çünkü ikisi de aşçıbaşının işi: aşçıbaşı kuralı da, fişi de yazar.
4. **EfRepository** (Infrastructure): fişi alır, EF Core'a çevirir. Gövdesi boş, işi Ardalis.Specification'ın `RepositoryBase`'i yapar.
5. **SQL Server**: `SELECT Id, Name, PlateCode FROM Cities ORDER BY PlateCode`.

Cevap aynı yoldan geri döner. Basit bir uç için bu fazla görünür. Asıl fayda karmaşık kurallarda (backend2'deki "dükkan aç": kategori geçerli mi, slug benzersiz mi, sahiplik) ve bütün projenin tek kalıba uymasında.

## 3. Web kelimeleri

**HTTP metodu** (fiil): GET = oku (hiçbir şeyi değiştirmez), POST = oluştur/gönder, PUT = var olanı güncelle, DELETE = sil.

**Uç (endpoint)** = adres + metot. `GET /api/v1/cities` bir uç, `POST /api/v1/owner/shops` başka bir uç. "Uç" Controller demek değil.

`http://localhost:5100/api/v1/shops?districtId=5` parçaları:

| Parça | Ad |
|---|---|
| `http://localhost:5100` | Base URL: sunucunun adresi (canlıda `https://nenerede.com` gibi) |
| `/api/v1/shops` | Endpoint / yol |
| `?districtId=5` | Query parametresi (filtre) |
| `/cities/{cityId}/districts` içindeki `{cityId}` | Route parametresi: değişen kısım |

Scalar adresindeki `#tag/shops/GET/api/v1/shops` kısmı yalnızca dokümantasyon sayfasında nereye kaydıracağını söyler.

**JSON**: veriyi metin olarak taşıyan biçim: `{ "id": 5, "name": "İstanbul" }`.

**Status kodları**: 200 başarılı, 201 oluşturuldu, 400 istek hatalı, 401 giriş yok, 403 yetkin yok, 404 bulunamadı, 429 çok istek, 500 sunucu hatası.

## 4. C# / mimari kelimeleri

**Interface (arayüz) = sözleşme.** "Bu sınıf şu metotlara sahip olacak" sözü. Gövde yok, sadece liste. `ICategoryService` sözdür, `CategoryService` sözü yerine getirir. Neden ayrı: Controller sadece sözü bilir; testte sahte bir sürüm verebilirsin; Application, SQL'i bilmeden "depocu lazım" diyebilir. Arayüzle sınıf aynı dosyada/klasörde durabilir, bu normal. Projeler arası ayrım yalnız arayüz bir projede, gerçeği başka projede olduğunda gerekir (`IRepository` Application'da, `EfRepository` Infrastructure'da).

**Abstract class** yarım sınıf: bazı şeyler hazır, bazıları "sen doldur". Tek başına `new` ile oluşturulamaz, sadece miras alınır (`BaseEntity` gibi).

**Generic `T`**: "tür sonra belli olacak". `IRepository<City>` şehir deposu, `IRepository<Shop>` dükkan deposu. Kod bir kez yazılır, her tür için çalışır.

**`record`**: sadece veri taşıyan kısa sınıf, değiştirilemez. **`sealed`**: kimse bundan türetemez. `sealed record PagedResponse<T>(Items, Total, Page, PageSize)` = sayfalı liste cevabı: bu sayfanın kayıtları, toplam kayıt sayısı, kaçıncı sayfa, sayfa boyutu.

**`public`**: projeler arası görünürlük (Api'nin bu sınıfı görebilmesi için). "İnternette herkes okur" demek değil. `internal` sadece kendi projesinde görünür.

**`IReadOnlyList<T>`**: okuyabildiğin ama ekleyip çıkaramadığın liste.

**`async` / `await` / `Task`**: veritabanı gibi beklemeli işleri iş parçacığını bloke etmeden yapmak. `await` "cevap gelene kadar bekle ama sunucuyu meşgul etme" demek. `CancellationToken`: istemci vazgeçerse işi yarıda kesmek için.

**Dependency Injection (DI)**: bir sınıf ihtiyacı olan nesneyi kendisi `new` ile yapmaz, yapıcı metodunda ister; sistem verir. `services.AddScoped<ILocationService, LocationService>()` demek: "biri `ILocationService` isterse ona bir `LocationService` ver; her HTTP isteği için yeni bir tane." Tablo alanı **değil**. Yeni tablo alanı bu satırı etkilemez; yalnız yeni bir servis sınıfı yazınca satır eklenir.

**Repository**: veriye erişimi saklayan arayüz ("şu tarife uyan kayıtları getir"). `IReadRepository<T>` yalnız okur, `IRepository<T>` okur ve yazar. Ayrı olmasının nedeni: sadece liste gösteren servise yazma yetkisi vermemek.

**Specification**: tek bir sorgunun kendi sınıfında yazılmış tarifi (filtre, sıralama, hangi alanlar). LINQ ile yazılır, EF Core SQL'e çevirir. Yeni sorgu = yeni Specification, `EfRepository`'ye dokunulmaz.

**`IAggregateRoot`**: Ardalis kütüphanesinin işaret (etiket) arayüzü, içinde metot yok. "Bu ana varlık için repository açılabilir" der. `ShopWorkingHour` gibi bir ana varlığın parçası olanlar bu etiketi taşımaz.

**Ardalis.Specification**: hazır NuGet paketi. `Specification<T>` taban sınıfını ve fişi SQL'e çeviren `RepositoryBase`'i verir.

**Entity** (varlık): veritabanında satırı olan sınıf (`City`, `Shop`). **Response / DTO**: dışarıya (JSON) giden şeklin sınıfı. Veritabanı sınıfı (`City`) doğrudan dışarı verilmez, çünkü içindeki bağlantılar ve iç alanlar sızar; dışarıya `CityResponse` gider.

**Service**: bir konunun iş mantığını toplayan sınıf (`LocationService`). Web servisi anlamında değil, "iş yapan sınıf".

**Slug**: adreste kullanılacak kısa, Türkçe karaktersiz ad: `Ümraniye Berberi` → `umraniye-berberi`. Dükkan sayfasının adresi ve QR kod bunu kullanır.

**Migration**: C# model değişikliğinin veritabanına uygulanan adım adım tarifi. **Seed**: başlangıç verisi (81 il, ilçeler, kategoriler). **EF Core**: C#'tan SQL üreten kütüphane. **Code-first**: önce C# sınıfı yazılır, tablo migration ile üretilir.

**User-secrets**: şifre/bağlantı gibi gizli ayarları klasörün dışında, bilgisayarda saklar, git'e girmez. **UserSecretsId**: o gizli deponun adı.

**Test klasörü** ne yapar: kodun doğru çalıştığını otomatik kontrol eder. `SlugTests` (Türkçe karakter doğru dönüşüyor mu), `ShopSpecificationTests` (filtre doğru mu), `ShopServiceTests` (servis doğru dükkanı veriyor mu), `DatabaseNameTests` (veritabanı adı ayarı doğru uygulanıyor mu). Gerçek SQL Server yerine bellekte sahte veritabanı kullanılır.

## 5. backend0 dosya haritası

Yol, `backend0/` altından başlar.

### Kök
| Dosya | Ne işe yarıyor |
|---|---|
| `NeNerede.slnx` | Çözüm dosyası: Visual Studio'da hangi projelerin birlikte açılacağı |
| `Directory.Build.props` | Bütün projelere ortak ayarlar (.NET sürümü, uyarılar) |
| `Directory.Packages.props` | NuGet paket sürümleri **tek yerde** (merkezi paket yönetimi) |
| `dotnet-tools.json` | Yerel araçlar (dotnet-ef: migration komutu) |
| `.gitignore` | Git'e girmeyecekler |
| `README.md`, `SURUM-NOTU.md`, `PROJE-REHBERI.md`, `YENIDEN-KURULUM.md`, `DEBUG0.md` | Belgeler: kısa giriş, bu sürümde ne yapıldı, harita, yapay zekâ için kurulum, debug adımları |

### Api (garson) – `src/NeNerede.Api`
| Dosya | Ne işe yarıyor |
|---|---|
| `Program.cs` | Uygulamanın başlangıcı: servisleri listeye yaz, uygulamayı kur, adresleri bağla, sunucuyu başlat |
| `Controllers/CitiesController.cs` | `GET /api/v1/cities` ve `/{cityId}/districts` |
| `Controllers/CategoriesController.cs` | `GET /api/v1/categories` |
| `Controllers/ShopsController.cs` | `GET /api/v1/shops?districtId=...` (sayfalı liste) |
| `appsettings.json` | Ayarlar: log seviyesi, `Database:Name` = NeNerede0 |
| `Properties/launchSettings.json` | F5'te hangi adres/port (5100) ve profil |
| `NeNerede.Api.csproj` | Proje dosyası: hangi projelere ve paketlere bağlı |

### Application (aşçıbaşı) – `src/NeNerede.Application`
| Dosya | Ne işe yarıyor |
|---|---|
| `DependencyInjection.cs` | `AddApplication()`: servisleri DI listesine yazar |
| `Abstractions/IRepository.cs` | `IRepository<T>` ve `IReadRepository<T>` sözleşmeleri |
| `Common/PagedResponse.cs` | Sayfalı liste cevabının şekli |
| `Locations/LocationService.cs` | `ILocationService` + il/ilçe listeleme |
| `Locations/LocationResponses.cs` | `CityResponse`, `DistrictResponse` (dışarı giden şekil) |
| `Locations/Specifications/CitiesOrderedSpec.cs` | İller, plakaya göre |
| `Locations/Specifications/DistrictsByCitySpec.cs` | Bir ilin ilçeleri, ada göre |
| `Categories/CategoryService.cs` | `ICategoryService`, `CategoryResponse`, `ActiveCategoriesSpec` (aktif kategoriler) |
| `Shops/ShopService.cs` | `IShopService` + ilçeye göre sayfalı dükkan listesi |
| `Shops/ShopResponses.cs` | `ShopSummaryResponse` (listedeki bir satır) |
| `Shops/Specifications/PublishedShopsInDistrictSpec.cs` | Yayındaki dükkanlar: sayma sorgusu, sayfa sorgusu ve ortak süzgeç |

### Domain (menü tanımı) – `src/NeNerede.Domain`
| Dosya | Ne işe yarıyor |
|---|---|
| `Common/BaseEntity.cs` | Her varlığın atası (`Id`) + `IAggregateRoot` etiketi |
| `Common/Slug.cs` | Türkçe metni adres adına çeviren saf mantık |
| `Locations/City.cs` | İl (81 tane, plaka kodu) |
| `Locations/District.cs` | İlçe (bir ile bağlı) |
| `Categories/Category.cs` | Kategori; silinmez, `IsActive` ile pasife alınır |
| `Shops/Shop.cs` | Ana varlık: dükkan. `Status`/`IsDeleted` dışarıdan atanamaz, metotlarla değişir |
| `Shops/ShopStatus.cs` | Dükkan durumları (taslak, yayında, ...) |

### Infrastructure (depocu) – `src/NeNerede.Infrastructure`
| Dosya | Ne işe yarıyor |
|---|---|
| `DependencyInjection.cs` | `AddInfrastructure()`: veritabanı bağlantısı, `AppDbContext`, `EfRepository` kaydı |
| `Persistence/AppDbContext.cs` | EF Core'un veritabanı nesnesi: her `DbSet` bir tablo |
| `Persistence/EfRepository.cs` | `IRepository`/`IReadRepository`'nin tek gerçeği |
| `Persistence/DatabaseName.cs` | Ayardaki veritabanı adını (NeNerede0) bağlantı dizesine uygular |
| `Persistence/DatabaseInitializer.cs` | Açılışta veritabanı yoksa oluşturur, migration'ı uygular, seed'i çağırır |
| `Persistence/Seed/DatabaseSeeder.cs` | Başlangıç verisini yükler (tablo boşsa) |
| `Persistence/Seed/cities.json` | 81 il ve ilçeleri |
| `Persistence/Configurations/*.cs` | Tablo kuralları (uzunluk, zorunluluk, benzersizlik, ilişki) |
| `Persistence/Migrations/*` | Tabloları oluşturan adım (`InitialCreate`), anlık görüntü (`ModelSnapshot`) |

### Test – `tests/NeNerede.UnitTests`
`SlugTests`, `ShopSpecificationTests`, `ShopServiceTests`, `DatabaseNameTests`; yardımcı: `Usings.cs`.

## 6. Müşteriyle konuşmak için (ileride)

Soru sorabilmek için önce bu kelimeleri bilmek gerekir. Bir projeye başlarken sorulacaklar: kim kullanacak ve kaç kişi; mobil mi web mi; veriler nerede durmalı ve yasal yükümlülük var mı (KVKK); girişi kim yapacak (kullanıcı, e-posta, sosyal giriş); ödeme var mı; bütçe ve süre; hangi sistemlerle konuşacak (WhatsApp, SMS, e-posta); sonradan büyür mü. Her cevap bir teknoloji kararına dönüşür: NeNerede'de bu kararların **neden** öyle verildiği `docs/adr/` klasöründe yazılı.
