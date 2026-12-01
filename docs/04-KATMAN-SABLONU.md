# 04 – Katman Şablonu: "Ümraniye'deki berberleri listele"

Amaç: kod yazmadan, bir isteğin hangi klasörden hangisine gittiğini ve **bir değişiklik için hangi dosyalara hangi sırayla dokunulacağını** görmek. İki yapı yan yana: **A) Sade Repository**, **B) Repository + Specification**. **Karar: B) Repository + Specification** (bkz. [ADR-004](adr/004-repository-specification.md)). A bölümü karşılaştırma için duruyor.

## 0. Eski isimlerle yeni isimlerin karşılığı

| Eski (WhatWhere) | Yeni (NeNerede) | Ne işe yarar |
|---|---|---|
| `Entity` | `NeNerede.Domain` | Tablolara karşılık gelen C# sınıfları (`Shop`, `District`, `Category`) ve iş kuralları |
| `Business` | `NeNerede.Application` | "Ne yapılacak" mantığı: servisler, arayüzler, DTO'lar |
| `Data` | `NeNerede.Infrastructure` | Veritabanı ile gerçek konuşma: EF Core, migration, repository uygulamaları |
| `Mvc` | `NeNerede.Api` | HTTP uçları (controller). Ekran yok, JSON döner |
| `Core` | Application içinde küçük yardımcılar | Slug üretici gibi ortak parçalar |
| Razor View'lar | `mobile/` (React Native) ve `web/` | Ekranlar artık istemcide |

## 1. İki ayrı yön vardır, karıştırma

- **İstek (çalışma) yönü:** Mobil → Api → Application → Infrastructure → SQL Server
- **Bağımlılık (proje referansı) yönü:** Api → Application → Domain. Infrastructure → Application. Domain hiçbir şeye bağlı değil.

Application, veritabanını doğrudan çağırmaz. Kendi içinde bir **arayüz** (`IShopRepository` veya `IRepository<Shop>`) tanımlar. Infrastructure bu arayüzü uygular. İstek yine SQL'e gider, ama referans yönü içeriye döner.

## 2. Senaryo

Kullanıcı mobil uygulamada **İstanbul → Ümraniye → Berber** seçiyor.

- Şehir ve ilçe listeleri kendi veritabanımızdaki `City` ve `District` tablolarından gelir (bir kez seed edilir, bkz. Bölüm 7).
- Uç noktalar:
  - `GET /api/v1/cities`
  - `GET /api/v1/cities/{cityId}/districts`
  - `GET /api/v1/shops?districtId=…&categoryId=…&page=1`
- Mobil: `ShopListScreen` → `useShops(districtId, categoryId)` kancası → API.

Domain, Api (uç sözleşmesi) ve mobil kısım iki yapıda **aynıdır**. Fark yalnızca sorgunun yaşadığı yerdedir.

## 3. Ortak parçalar (iki yapıda da aynı)

```
Domain/
  Shops/Shop.cs, ShopStatus.cs
  Locations/City.cs, District.cs
  Categories/Category.cs
Application/
  Shops/ShopService.cs               isteği alır, sonucu ShopSummaryResponse'a çevirir
  Shops/ShopSummaryResponse.cs       API'nin döndürdüğü şekil (Entity değil)
  Shops/ShopListRequest.cs           districtId, categoryId, page
Infrastructure/
  Persistence/AppDbContext.cs        EF Core: tablolar ve ilişkiler
  Persistence/Configurations/ShopConfiguration.cs
  Persistence/Migrations/
Api/
  Controllers/ShopsController.cs     GET /shops → ShopService
mobile/
  src/api/shops.ts                   API çağrısı
  src/hooks/useShops.ts
  app/(customer)/shops.tsx           ekran
```

## 4A. Sade Repository: sorgu repository'de yaşar

```
Application/
  Abstractions/IShopRepository.cs     ← metot: "ilçe ve kategoriye göre listele"
Infrastructure/
  Persistence/Repositories/ShopRepository.cs   ← sorgu burada yazılı (Where, Include)
```

Akış: `ShopsController` → `ShopService` → `IShopRepository` → `ShopRepository` → `AppDbContext` → SQL

Her yeni sorgu = `IShopRepository`'ye yeni metot + `ShopRepository`'ye uygulaması.

## 4B. Repository + Specification: sorgu ayrı sınıfta yaşar

```
Application/
  Abstractions/IRepository.cs          ← bir kez, genel (Ardalis.Specification'dan)
  Shops/Specifications/
    PublishedShopsByDistrictSpec.cs    ← YENİ SORGU = bu dosya
Infrastructure/
  Persistence/EfRepository.cs          ← bir kez, genel
```

Akış: `ShopsController` → `ShopService` → `IRepository<Shop>` + **`PublishedShopsByDistrictSpec`** → `EfRepository` → `AppDbContext` → SQL

Spec, "yayında olan, şu ilçede, şu kategoride, sayfa 1" bilgisini taşıyan **sorgu tarifidir**. Repository onu alır ve çalıştırır. `IRepository` hiç değişmez.

## 5. Değişiklik senaryoları: nereye dokunulur

### 5.1 Yeni filtre: "şu an açık olanlar"

| Sıra | A) Sade Repository | B) Repository + Specification |
|---|---|---|
| 1 | `ShopListRequest`'e `openNow` ekle | `ShopListRequest`'e `openNow` ekle |
| 2 | `IShopRepository` metoduna parametre ekle | Spec'e parametre ve koşul ekle |
| 3 | `ShopRepository` sorgusunu güncelle | (yok, `IRepository` dokunulmaz) |
| 4 | `ShopService` parametreyi aktarır | `ShopService` parametreyi aktarır |
| 5 | `ShopsController` query parametresi ekle | `ShopsController` query parametresi ekle |
| 6 | Mobil: `shops.ts`, `useShops.ts`, filtre arayüzü | Mobil: aynı |
| Dokunulan arka uç dosyası | 5 | 4 |

### 5.2 Yeni sorgu: "popüler dükkanlar"

- **A:** `IShopRepository`'ye yeni metot, `ShopRepository`'ye uygulama, serviste yeni metot, controller ucu.
- **B:** Yeni `PopularShopsSpec.cs`, serviste yeni metot, controller ucu. Repository dosyaları aynı kalır.

### 5.3 Yeni alan: `Shop.InstagramUrl`

Veri şekli değişiyor, sorgu değil. İki yapıda **aynı sıra**:

1. `Domain/Shops/Shop.cs`: alanı ekle
2. `Infrastructure/.../ShopConfiguration.cs`: uzunluk ve zorunluluk
3. Migration oluştur ve veritabanına uygula
4. `Application/Shops/ShopSummaryResponse.cs` (ve gerekirse detay DTO'su): alanı ekle
5. Servisteki eşleme (mapping) satırı
6. Mobil: tip tanımı ve ekran

### 5.4 Yeni özellik eklerken genel sıra

Her zaman içeriden dışarıya:

**Domain → Application (arayüz, DTO, servis) → Infrastructure (uygulama, migration) → Api (uç) → mobil.**

Önce test yaz veya ekle (Application'da servis testi), sonra dışa doğru ilerle.

## 6. Test ve "mock" farkı

- **Mock:** Gerçek bağımlılığın yerine konan sahte nesne. Servis testinde gerçek veritabanı yerine, "bu sorguya şu listeyi döndür" diyen sahte repository kullanılır. Test hızlı olur, veritabanı gerekmez.
- **A'da:** Mock'lanacak arayüz `IShopRepository`. Sorgunun doğruluğu (Where, Include) mock'la test edilemez, ayrıca veritabanı testi gerekir.
- **B'de:** Servis `IRepository<Shop>`'u mock'lar. Spec ise ayrı küçük bir testle (bellekte liste üzerinde) doğrulanır. Sorgu mantığı servisten ayrı sınanır.

## 7. Şehir ve ilçe listesi

- Kendi veritabanımızda `City` ve `District` tabloları olur. Eski projedeki 81 il ve ilçe verisi bir kez **seed** edilir (başlangıçta tabloya yazılır).
- Mobil dropdown'lar bizim API'den (`/cities`, `/cities/{id}/districts`) beslenir.
- Dışarıdaki hazır bir "il/ilçe API"sini her istekte çağırmak önerilmez: çalışmazsa, hız sınırı koyarsa veya veri değişirse uygulamamız kırılır. Hazır açık kaynak veri kümelerini **tek seferlik içe aktarma kaynağı** olarak kullanmak serbest. Belirli bir kaynağı henüz doğrulamadık.

## 8. Karar için ölçüt

- Hızlı, az kod, tek kişi, sorgu sayısı az → doğrudan DbContext (ADR-002'nin mevcut hali)
- Katman düzeni ve öğrenme önemli, ama az kavram → **A) Sade Repository**
- Sorgular çoğalacak, test ve tekrar kullanım önemli, standart referans (eShopOnWeb) → **B) Repository + Specification**
