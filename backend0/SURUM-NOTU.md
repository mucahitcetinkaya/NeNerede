# backend0 – Sürüm notu

Tarih: 30.11.2026
Durum: **Dondurulmuş sürüm.** Bu klasörde değişiklik yapılmaz. Sonraki adım `backend1` klasörüne kopyalanarak yapılır.

## Bu sürümde ne var

Çalışan bir iskelet ve ilk dikey dilim: **il → ilçe → kategori → dükkan listesi.**

- .NET 10, EF Core 10, SQL Server, Repository + Specification ([ADR-004](../docs/adr/004-repository-specification.md))
- 4 katman: `Domain`, `Application`, `Infrastructure`, `Api` + `NeNerede.UnitTests`
- Veritabanı `NeNerede`: uygulama ilk çalıştığında **yoksa kendisi oluşturur**, tabloları kurar ve veriyi yükler
- Yüklenen veri: 81 il, 975 ilçe, 10 kategori, 3 demo dükkan (Ümraniye)
- 13 birim testi (slug, specification, mock'lu servis testi)

## Uçlar

| Metot | Yol | Not |
|---|---|---|
| GET | `/health` | |
| GET | `/api/v1/cities` | 81 il, plaka sırasıyla |
| GET | `/api/v1/cities/{cityId}/districts` | il yoksa 404 |
| GET | `/api/v1/categories` | aktif kategoriler |
| GET | `/api/v1/shops?districtId=&categoryId=&page=&pageSize=` | `districtId` zorunlu, yoksa 400 |

API sayfası: `http://localhost:5100/scalar/v1`

## Tablolar

| Tablo | Satır | Not |
|---|---|---|
| `Cities` | 81 | `PlateCode` benzersiz |
| `Districts` | 975 | (şehir, ad) benzersiz |
| `Categories` | 10 | `Slug` benzersiz |
| `Shops` | 3 | `Slug` benzersiz, silinenler (`IsDeleted`) sorgulardan gizli |
| `__EFMigrationsHistory` | 1 | EF'in kendi tablosu |

## Slug nedir

Bir adın adreste kullanılabilir hâli. `Demo Berber Ahmet` → `demo-berber-ahmet`. Türkçe karakterler çevrilir, boşluk tire olur. Dükkan sayfası, QR linki ve kategori adresi için kullanılacak: `/demo-berber-ahmet`. Tabloda benzersizdir. **Bilinen eksik:** aynı adlı iki dükkan eklenirse çakışır. Dükkan oluşturma gelince sonuna `-2` eklenecek.

## Nasıl çalıştırılır

```powershell
cd C:\Users\Meyer\Desktop\MMCClaude\NeNerede\backend0

# bir kez: bağlantı bilgisini bu bilgisayara kaydet (dosyaya yazılmaz)
dotnet user-secrets set "ConnectionStrings:Default" "Server=<sunucu>;User Id=<kullanıcı>;Password=<şifre>;Encrypt=True;TrustServerCertificate=True" --project src/NeNerede.Api

dotnet run --project src/NeNerede.Api --launch-profile http
```

Başka bir bilgisayarda yalnızca bağlantı bilgisi değişir. Veritabanı yoksa uygulama kendisi kurar. Kullanılan SQL kullanıcısının veritabanı oluşturma yetkisi olmalı.

Testler: `dotnet test NeNerede.slnx`

## Alınan kararlar

- Veritabanı SQL Server ([ADR-001](../docs/adr/001-veritabani-sql-server.md), önerildi)
- Repository + Specification ([ADR-004](../docs/adr/004-repository-specification.md), kabul edildi)
- Abonelik ödemesi web'de ([ADR-003](../docs/adr/003-abonelik-odemesi-webde.md), önerildi)
- Paket sürümleri tek yerde: `Directory.Packages.props`. EF Core 10.0.15, Ardalis.Specification 10.0.0
- Solution dosyası `.slnx` ve elle yazıldı, çünkü `dotnet sln add` bu SDK'da hatalı davrandı

## Sonradan eklendi (01.12.2026): sürüm başına veritabanı

Bu klasör artık **NeNerede0** veritabanını kullanır. Diğer sürümlerin veritabanlarıyla karışmaz. (Bu klasör dondurulmuştu; bu değişiklik backend0, 1 ve 2'ye tek seferlik uygulandı.)

- Ad `src/NeNerede.Api/appsettings.json` içinde: `"Database": { "Name": "NeNerede0" }`
- Gizli bağlantı dizesi (`user-secrets`) yalnızca sunucu, kullanıcı ve şifre taşır. İçinde `Database=...` varsa ayardaki ad onun **yerine** kullanılır. Aynı gizli bilgi tüm sürümlerde çalışır
- Veritabanı yoksa ilk çalıştırmada oluşturulur, 1 migration (`InitialCreate`) uygulanır ve başlangıç verisi eklenir
- **Silme veya sıfırlama özelliği yok.** Sıfırdan başlamak istersen veritabanını SSMS'ten elle silersin, bir sonraki çalıştırmada yeniden kurulur
- Kod: `Infrastructure/Persistence/DatabaseName.cs` (adı bağlantı dizesine uygular) ve `Infrastructure/DependencyInjection.cs`. Açılış logu artık hangi veritabanının hazır olduğunu yazar
- Yeni testler: `DatabaseNameTests` (6 test). Bu sürümde toplam **19** test

## Bilinen eksikler

- Kimlik doğrulama yok (Identity, JWT). `Shop.OwnerId` şimdilik boş metin alanı
- Dükkan ekleme, düzenleme, yayınlama uçları yok
- Menü, randevu, abonelik yok
- Sadece geliştirme ortamında otomatik veritabanı kurulumu var
- Bağlantı için `sa` hesabı kullanılıyor. Canlıda uygulamaya özel, kısıtlı yetkili hesap açılmalı
- Ardalis.Specification paketinin bakım ve lisans durumu henüz kontrol edilmedi
- Bu bilgisayarda `git` kurulu değil, sürüm takibi klasörlerle yapılıyor

## Sıradaki sürümler (öneri)

| Klasör | İçerik |
|---|---|
| `backend1` | Kimlik: ASP.NET Identity, JWT, refresh token, roller (Customer, Owner, Admin), kayıt ve giriş uçları |
| `backend2` | Esnaf dükkan yönetimi: dükkan oluştur, düzenle, yayınla, çalışma saatleri, sahiplik kontrolü, slug çakışması |
| `backend3` | Menü bölümleri ve kalemleri, fotoğraf yükleme (`IFileStorage`) |
| `backend4` | Hizmetler ve randevu |
| `backend5` | Plan ve abonelik (Strategy deseni), Iyzico (Adapter) |

Mobil uygulama ayrı klasörlerde ilerler (`mobile0`, `mobile1`, ...). İlk mobil sürüm için Node.js kurulması gerekiyor.
