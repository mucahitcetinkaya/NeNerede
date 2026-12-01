# 02 – Mimari, İsimlendirme ve Yol Haritası

## 1. Teknoloji seçimi

| Katman | Seçim | Neden |
|---|---|---|
| Mobil | **React Native + Expo (TypeScript), Expo Router** | iOS ve Android tek kod, kurulum kolay, yayın (EAS) kolay |
| Mobil veri | TanStack Query, React Hook Form + zod, Zustand (yalnızca oturum) | Sunucu verisi önbelleği ve form doğrulaması hazır gelir |
| Web (herkese açık) | React + Vite + TypeScript (küçük, ayrı site) | Arama motoru ve hızlı QR menü için. Expo web tek sayfa uygulama olduğundan menü sayfası için ağır kalır |
| API | **.NET 10 Web API** (controller veya minimal API, OpenAPI/Swagger) | Eski bilgi birikimi, LTS |
| Veri | EF Core 10 + **SQL Server** | Bilgisayarda mevcut. Sonra Azure SQL'e taşınır |
| Kimlik | ASP.NET Core Identity + JWT (kısa ömürlü) + refresh token | Mobil için çerez yerine token |
| Doğrulama | FluentValidation | DTO doğrulaması tek yerde |
| Loglama | Serilog | |
| Test | xUnit + Testcontainers veya SQLite in-memory | Birim ve entegrasyon testi |
| Dosya | `IFileStorage` arayüzü: önce disk, sonra Azure Blob / S3 | Fotoğraflar veritabanında tutulmaz |
| Bildirim | Önce e-posta, sonra Expo Push | |
| CI | GitHub Actions: build + test | |

**Repository deseni kararı:** Genel `IRepository<T>` + **Specification** (bkz. [ADR-004](adr/004-repository-specification.md)). Sorgular Application'da küçük Spec sınıfları olur, tek `EfRepository<T>` Infrastructure'da EF Core ile çalışır. Raporlama gibi Spec'e sığmayan sorgular için ayrı sorgu servisi yazılır. Mülakatta anlatılacak desenler gerçek yerinde kullanılır: **Strategy** (abonelik planı kuralları), **Factory** (bildirim kanalı), **Adapter** (Iyzico, WhatsApp), **Options** ve **DI** her yerde.

## 2. Klasör yapısı

```
NeNerede/
  docs/
  backend/
    NeNerede.slnx
    src/
      NeNerede.Api/             # controller, middleware, Program.cs
      NeNerede.Application/     # servisler, DTO, doğrulayıcılar, arayüzler
      NeNerede.Domain/          # varlıklar, enum, iş kuralları (bağımlılığı yok)
      NeNerede.Infrastructure/  # EF Core, Identity, dosya, e-posta, Iyzico
    tests/
      NeNerede.UnitTests/
      NeNerede.IntegrationTests/
  mobile/
    app/                        # Expo Router ekranları
      (auth)/  (owner)/  (customer)/
    src/
      api/        # API istemcisi (OpenAPI'den üretilmiş tipler)
      components/  hooks/  i18n/  theme/  store/
  web/
    src/pages/  src/components/
```

Bağımlılık yönü: `Api → Application → Domain`, `Infrastructure → Application, Domain`. Domain hiçbir şeye bağlı değildir. (Eski projedeki hata: Data katmanı MVC paketlerine bağlıydı. Tekrarlanmayacak.)

## 3. İsimlendirme kuralları

- **Ürün adı:** NeNerede. Kod, klasör ve namespace: `NeNerede.*`
- **Kod dili İngilizce**, **arayüz metni Türkçe** (i18n dosyaları `tr.json`, `en.json`). README ve kod yorumları İngilizce (portföy ve yurtdışı başvurusu için).
- C#: sınıf ve metot `PascalCase`, alan `_camelCase`, arayüz `I` ile başlar, async metot `Async` ile biter (`CreateShopAsync`).
- DTO'lar: `CreateShopRequest`, `ShopResponse`, `ShopSummaryResponse`. Entity asla API'den dönmez.
- API rotaları: küçük harf, çoğul, tire: `/api/v1/shops`, `/api/v1/shops/{id}/menu-items`.
- TypeScript: bileşen `PascalCase.tsx`, hook `useXxx.ts`, dosya ve klasör `kebab-case`.
- Dükkan `slug`: Türkçe karakterler çevrilir (ı→i, ş→s…), küçük harf, tire. Benzersiz. Eski `Jobs.GetUrl` mantığı buraya taşınabilir.
- Dal ve commit: `feat/…`, `fix/…`; commit mesajı İngilizce, kısa, emir kipi.
- Tüm tarihler UTC saklanır, gösterimde Europe/Istanbul.
- Silme: `IsDeleted` (soft delete) + global sorgu filtresi.

## 4. Veri modeli

```
User (Identity)           Id, Email, FullName, Phone, CreatedAt
Role                      Customer | Owner | Admin

City                      Id, Name, PlateCode
District                  Id, CityId, Name
Category                  Id, Name, Slug, Icon, IsActive

Shop                      Id, OwnerId→User, Name, Slug(unique), Description,
                          CategoryId, CityId, DistrictId, Address,
                          Latitude?, Longitude?, Phone, WhatsAppNumber,
                          LogoUrl, CoverUrl, Status(Draft|Published|Suspended),
                          IsDeleted, CreatedAt, UpdatedAt
ShopWorkingHour           Id, ShopId, DayOfWeek, OpenTime, CloseTime, IsClosed
ShopPhoto                 Id, ShopId, Url, SortOrder

MenuSection               Id, ShopId, Name, SortOrder
MenuItem                  Id, SectionId, Name, Description, Price(decimal), PhotoUrl,
                          IsAvailable, SortOrder

Service                   Id, ShopId, Name, DurationMinutes, Price?, IsActive
Appointment               Id, ShopId, ServiceId, CustomerId?→User, CustomerName,
                          CustomerPhone, StartsAt, EndsAt,
                          Status(Pending|Confirmed|Rejected|Cancelled|Completed), Note

Plan                      Id, Code(Free|Esnaf), Name, MonthlyPrice, Limits(json)
Subscription              Id, OwnerId, PlanId, Status, StartedAt, ExpiresAt, ProviderRef
Favorite                  UserId, ShopId
ShopView                  Id, ShopId, Source(Qr|Web|App), At   (sayaç, istatistik için)
RefreshToken              Id, UserId, TokenHash, ExpiresAt, RevokedAt
```

Eski projeden alınanlar: `City`, `Town`→`District`, `Category`, `Shop`, `Boss`→artık `Owner` ve kullanıcıya **bağlı**. Atılanlar: `Cart`, `CartItem`, `Order`, `OrderItem`, `SaleMembership` (yerine `Plan` + `Subscription`).

İlk veri (seed): 81 il ve ilçeler eski projenin `wwwroot\json\cities.json` ve veritabanından alınır.

## 5. API taslağı (`/api/v1`)

**Auth:** `POST /auth/register`, `/auth/login`, `/auth/refresh`, `/auth/logout`, `/auth/forgot-password`, `/auth/reset-password`, `GET /auth/confirm-email`

**Herkese açık (giriş gerekmez)**
- `GET /cities`, `GET /cities/{id}/districts`, `GET /categories`
- `GET /shops?cityId=&districtId=&categoryId=&q=&page=` (sadece `Published`)
- `GET /shops/by-slug/{slug}` (profil, saatler, menü)
- `GET /shops/{id}/availability?serviceId=&date=` (boş saatler)
- `POST /shops/{id}/appointments` (hesapsız da olur, telefon ve ad ile)
- `POST /shops/{id}/views` (QR / web sayacı)

**Esnaf (`Owner`)**
- `POST /me/shop`, `GET|PUT /me/shop`, `POST /me/shop/publish`
- `PUT /me/shop/working-hours`, `POST /me/shop/photos`
- `GET|POST|PUT|DELETE /me/shop/menu-sections` ve `/menu-items`
- `GET|POST|PUT|DELETE /me/shop/services`
- `GET /me/shop/appointments?status=`, `POST /me/shop/appointments/{id}/confirm|reject`
- `GET /me/shop/stats`, `GET /me/shop/qr` (PNG / PDF)
- `GET /me/subscription`

**Müşteri (`Customer`)**
- `GET /me/appointments`, `POST /me/appointments/{id}/cancel`, `GET|PUT|DELETE /me/favorites`

**Admin**
- `GET /admin/shops?status=`, `POST /admin/shops/{id}/suspend|approve`, kategori ve plan yönetimi

Hata biçimi: RFC 7807 `ProblemDetails`. Sayfalama: `page`, `pageSize`, yanıtta `total`.

## 6. Güvenlik notları

- Parolalar Identity ile hash'lenir. Kart bilgisi **hiçbir zaman** bizim sunucumuzdan geçmez (Iyzico'nun barındırdığı ödeme formu).
- Anahtarlar kodda olmaz: `dotnet user-secrets` (geliştirme), ortam değişkeni veya Key Vault (canlı). Eski projedeki sabit Iyzico anahtarları taşınmaz.
- Yetki kontrolü sahiplik bazlı: esnaf yalnızca `OwnerId == kendi Id` olan dükkanı değiştirir. Bunun testi yazılır.
- Hız sınırı (rate limit) giriş ve randevu uçlarında. Randevu spam'ine karşı telefon başına günlük limit.
- Dosya yükleme: tür ve boyut kontrolü, yeniden adlandırma, görselleri küçültme.
- KVKK: kişisel veri minimumda tutulur, hesap silme uç noktası eklenir.

## 7. Bilinen riskler (karar gerektirir)

1. **Mağaza kuralları:** Apple ve Google, uygulama içinde satılan dijital abonelikler için kendi ödeme sistemini isteyebilir. Planımız: abonelik ödemesi **web'de**, uygulama yalnızca giriş yapıp kullanır. Yayından önce güncel mağaza kurallarından doğrulanacak.
2. **Randevu bildirimi:** WhatsApp Business API ücretli ve onay gerektirir. MVP'de e-posta ve push, WhatsApp yalnızca `wa.me` linki.
3. **Fotoğraf maliyeti:** Disk yerine bulut depolama gerekecek. Boyut limiti planlara bağlı.
4. **Rehberin tohumlanması:** Esnaf eklemeden rehber boş kalır. Plan: ilk 20 dükkanı elle, esnafla birlikte kur.
5. **İş sözleşmesi:** Ek iş yasağı veya fikri mülkiyet maddesi varsa kontrol et.

## 8. Yol haritası

**Faz 0 – Doğrulama (kod yok):** 10 esnafla konuş, fiyatı ve en çok istenen modülü öğren. Sonuca göre MVP modülleri değişebilir.

**Faz 1 – Temel (backend + mobil iskelet)**
- [x] `backend` çözümü, 4 proje, SQL Server bağlantısı, ilk migration (30.11.2026)
- [x] Identity + JWT + refresh token, rol ve sahiplik testleri (backend1, 30.11.2026)
- [x] Esnaf dükkan yönetimi: oluştur, düzenle, çalışma saatleri, yayınla, sahiplik kontrolü (backend2, 01.12.2026)
- [x] İl / ilçe / kategori seed'i (eski veriden)
- [ ] Expo projesi, tema, i18n, giriş ve kayıt ekranları, API istemcisi

**Faz 2 – Esnaf aracı (MVP çekirdeği)**
- [ ] Dükkan kurulum sihirbazı, profil, çalışma saatleri, fotoğraf yükleme
- [ ] Menü bölümleri ve kalemleri
- [ ] QR üretimi, paylaşma, `web/` herkese açık dükkan ve menü sayfası
- [ ] Sayaç (görüntüleme)

**Faz 3 – Randevu ve müşteri modu**
- [ ] Hizmetler, boş saat hesabı, randevu akışı, bildirim
- [ ] Müşteri: keşfet, arama, dükkan detayı, favori, randevularım

**Faz 4 – Para ve yayın**
- [ ] Plan ve abonelik, Iyzico (web'de), plan limitleri (Strategy deseni)
- [ ] Admin paneli (küçük web), CI, test ortamı, canlı ortam
- [ ] Mağaza yayını (TestFlight / Play iç test) ve ilk esnaf grubu

## 9. Sıradaki somut adım

Faz 1'in ilk maddesi: `backend` çözümünü oluşturmak.

**Bilgisayarın durumu (30.11.2026'da kontrol edildi)**
- .NET: SDK 11.0.100 kurulu. .NET 10 çalışma zamanı (10.0.15) ve 10 hedefleme paketi de var. Projeler `net10.0` hedefler (LTS), SDK 11 ile derlenir. İstenirse `global.json` ile SDK sabitlenir.
- SQL Server: varsayılan örnek (`MSSQLSERVER`) ve LocalDB (`SqlLocalDB.exe`) kurulu. Geliştirmede LocalDB veya varsayılan örnek kullanılabilir.
- **Node.js kurulu değil.** Mobil (Expo) ve web için gerekli. Faz 1'in mobil kısmından önce Node.js LTS kurulmalı. Telefonda deneme için Expo Go uygulaması yeter, Android Studio ilk aşamada şart değil.
