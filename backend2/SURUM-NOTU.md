# backend2 – Sürüm notu

Tarih: 01.12.2026
Kaynak: `backend1` kopyası. Üzerine esnaf dükkan yönetimi eklendi.
Durum: **Güncel çalışma sürümü.** Bir sonraki adım `backend3` klasörüne kopyalanarak yapılır.

## Bu sürümde ne eklendi

Esnaf (`Owner` rolü) kendi dükkanını oluşturur, düzenler, çalışma saatlerini girer, yayınlar ve siler. Müşteri, yayındaki dükkanı slug ile açabilir. Karar: [ADR-006](../docs/adr/006-sahiplik-ve-slug.md).

- **Dükkan oluşturma:** Ad, kategori, ilçe (il, ilçeden bulunur), açıklama, adres, telefon, WhatsApp. Dükkan **taslak** (`Draft`) başlar, müşteriler görmez
- **Slug:** Addan üretilir. Aynı ad varsa `-2`, `-3` eklenir. Silinmiş dükkanın slug'ı da dolu sayılır. Ad değişse bile slug **değişmez** (basılı QR kod ve paylaşılan bağlantılar bozulmasın)
- **Düzenleme:** Ad, kategori, ilçe, iletişim bilgileri
- **Çalışma saatleri:** Haftanın yedi günü tek istekte gönderilir (pazartesi başlangıçlı sırayla döner). Kapalı gün saat taşımaz. Kapanış, açılıştan sonra olmalı
- **Yayınlama:** En az bir telefon veya WhatsApp numarası gerekir. İki kez yayınlamak zararsız. Yayından kaldırınca dükkan taslağa döner
- **Silme:** Yumuşak silme. Dükkan herkesten gizlenir, veri durur
- **Sahiplik kontrolü:** Esnaf kimliği **her zaman token'dan** alınır, istek gövdesinden asla. Başkasının dükkanı için her işlem `404 shop_not_found` verir. Böylece dükkanın var olup olmadığı bile sızmaz
- **Durdurulmuş dükkan:** Yönetici durdurduysa esnaf yayınlayamaz ve geri alamaz (`403 shop_suspended`). Yönetici paneli sonraki sürümlerde
- **Herkese açık dükkan sayfası:** `GET /api/v1/shops/{slug}`: ad, açıklama, iletişim, kategori, il, ilçe, çalışma saatleri
- Enum değerleri JSON'da yazı olarak döner (`"Monday"`, `"Draft"`)
- `Result<T>`: artık `return value;` ile başarı da döner (örtülü dönüşüm)

## Yeni uçlar

| Metot | Yol | Yetki | Not |
|---|---|---|---|
| GET | `/api/v1/owner/shops` | Owner | Kendi dükkanları, taslaklar dahil, yeniden eskiye |
| GET | `/api/v1/owner/shops/{shopId}` | Owner | 404 başkasınınki için de |
| POST | `/api/v1/owner/shops` | Owner | 201, taslak. 400: `category_invalid`, `district_invalid`, alan hataları |
| PUT | `/api/v1/owner/shops/{shopId}` | Owner | Slug değişmez |
| PUT | `/api/v1/owner/shops/{shopId}/working-hours` | Owner | `{ "days": [ {day, isClosed, opensAt, closesAt} x7 ] }`. 400 `working_hours_invalid` |
| POST | `/api/v1/owner/shops/{shopId}/publish` | Owner | 400 `shop_incomplete` (telefon yok), 403 `shop_suspended` |
| POST | `/api/v1/owner/shops/{shopId}/unpublish` | Owner | |
| DELETE | `/api/v1/owner/shops/{shopId}` | Owner | 204 |
| GET | `/api/v1/shops/{slug}` | herkese açık | Yalnız yayındaki dükkan, yoksa 404 |

Yetkisiz: token yoksa 401, `Customer` rolüyle 403.

Örnek çalışma saati isteği:

```json
{ "days": [
  { "day": "Monday",   "isClosed": false, "opensAt": "09:00:00", "closesAt": "18:00:00" },
  { "day": "Sunday",   "isClosed": true,  "opensAt": null,       "closesAt": null }
  /* ... Tuesday-Saturday de gönderilmeli, toplam 7 gün */
] }
```

## Veritabanı

Yeni migration `AddShopWorkingHours` (20261201053811): yalnızca `ShopWorkingHours` tablosu (ShopId, Day, IsClosed, OpensAt, ClosesAt; `(ShopId, Day)` benzersiz; saat sütunları SQL Server `time(0)`). Mevcut tablolara dokunmaz.

Bu sürüm **`NeNerede2`** veritabanını kullanır ve ilk çalıştırmada sıfırdan kurar (üç migration sırayla). Eski ortak `NeNerede` veritabanına dokunmaz. Doğrulama geçici veritabanında yapıldı.

## Nasıl çalıştırılır ve denenir

```powershell
cd C:\Users\Meyer\Desktop\MMCClaude\NeNerede\backend2
dotnet run --project src/NeNerede.Api --launch-profile http
```

API sayfası: `http://localhost:5100/scalar/v1`. Esnaf uçlarını denemek için önce `register` ile `Owner` hesabı açıp `accessToken`'ı Scalar'da "Bearer" alanına yapıştır.

Uçtan uca betik (test hesapları ve test dükkanları açar):

```powershell
.\scripts\smoke-test.ps1 -BaseUrl http://localhost:5100
```

Testler: `dotnet test NeNerede.slnx` (61 test)

## Testler

- 31 test backend1'den
- 4 yeni slug testi (`Slug.Unique`: boş, dolu, numaralı, uzun ad, latin harfsiz ad)
- 20 yeni test (`OwnerShopServiceTests`): oluşturma, slug çakışması, silinmiş slug, kategori ve ilçe doğrulaması, sahiplik (başkasının dükkanı için altı işlemin hepsi 404), düzenleme, yayın ve yayından kaldırma, genel sayfa, silme, çalışma saatleri (kurma, değiştirme, kapalı gün, eksik gün, geçersiz saat, hatalı istek eskisini bozmaz)
- Testler sahte nesne kullanmaz: gerçek servis ve gerçek repository, EF bellek veritabanı üzerinde
- `scripts/smoke-test.ps1`: 49 kontrol (22 kimlik + 27 dükkan yönetimi), gerçek HTTP ve gerçek SQL Server ile geçti

## Sonradan eklendi (01.12.2026): sürüm başına veritabanı

Bu klasör artık **NeNerede2** veritabanını kullanır. Diğer sürümlerin veritabanlarıyla karışmaz. (Bu klasör dondurulmuştu; bu değişiklik backend0, 1 ve 2'ye tek seferlik uygulandı.)

- Ad `src/NeNerede.Api/appsettings.json` içinde: `"Database": { "Name": "NeNerede2" }`
- Gizli bağlantı dizesi (`user-secrets`) yalnızca sunucu, kullanıcı ve şifre taşır. İçinde `Database=...` varsa ayardaki ad onun **yerine** kullanılır. Aynı gizli bilgi tüm sürümlerde çalışır
- Veritabanı yoksa ilk çalıştırmada oluşturulur, 3 migration (`InitialCreate`, `AddIdentity`, `AddShopWorkingHours`) uygulanır ve başlangıç verisi eklenir
- **Silme veya sıfırlama özelliği yok.** Sıfırdan başlamak istersen veritabanını SSMS'ten elle silersin, bir sonraki çalıştırmada yeniden kurulur
- Kod: `Infrastructure/Persistence/DatabaseName.cs` (adı bağlantı dizesine uygular) ve `Infrastructure/DependencyInjection.cs`. Açılış logu artık hangi veritabanının hazır olduğunu yazar
- Yeni testler: `DatabaseNameTests` (6 test). Bu sürümde toplam **61** test

## Bilinen eksikler

- Aynı anda iki istek aynı slug'ı üretirse ikincisi veritabanındaki benzersiz indekse takılır ve 500 verir. Nadir, sonra yeniden deneme eklenecek
- Esnaf başına dükkan sayısı sınırsız. Plan limitleri abonelik sürümünde (backend5)
- Çalışma saatinde gece yarısını aşan vardiya yok (kapanış, açılıştan sonra olmalı). Mola ve ikinci vardiya yok
- Kategori ve ilçe değişince slug değişmez, adres koordinatı ve harita yok
- Yönetici (Admin) uçları yok: dükkan durdurma/açma henüz yalnız veritabanından yapılabilir
- Fotoğraf yok (backend3)
- e-posta doğrulama, şifre sıfırlama, eşzamanlı refresh koruması hâlâ yok (backend1 notuna bak)
- Bağlantı için hâlâ `sa` hesabı. Canlıda kısıtlı hesap şart

## Sıradaki sürüm

`backend3`: menü ve fiyat listesi (bölümler, kalemler), fotoğraf yükleme (`IFileStorage` arayüzü arkasında) ve herkese açık menü sayfası için uçlar. Mobil tarafta `mobile0` Node.js kurulduğu için başlayabilir.
