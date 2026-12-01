# backend1 – Sürüm notu

Tarih: 30.11.2026
Kaynak: `backend0` kopyası. Üzerine kimlik doğrulama eklendi.
Durum: **Güncel çalışma sürümü.** Bir sonraki adım `backend2` klasörüne kopyalanarak yapılır.

## Bu sürümde ne eklendi

Kayıt, giriş, oturum yenileme ve rol tabanlı kimlik. Karar: [ADR-005](../docs/adr/005-kimlik-identity-jwt.md).

- **ASP.NET Core Identity** ile kullanıcı, rol ve şifre yönetimi (`ApplicationUser`: ad soyad, kayıt tarihi)
- **Roller:** `Customer`, `Owner`, `Admin`. Kayıtta yalnızca Customer veya Owner seçilebilir. Admin kendi kendine açılamaz
- **JWT access token:** 15 dakika, HS256, içinde kullanıcı kimliği, e-posta, ad ve roller
- **Refresh token:** 30 gün, rastgele ve tek kullanımlık. Veritabanında yalnızca SHA-256 özeti tutulur. Her yenilemede yenisi verilir, eskisi iptal olur
- **Çalıntı token koruması:** İptal edilmiş bir refresh token tekrar gelirse o kullanıcının tüm oturumları kapatılır
- **Kilitlenme:** 5 hatalı şifrede 5 dakika kilit
- **Şifre kuralı:** en az 8 karakter ve en az bir rakam
- **Hız sınırı:** giriş uçlarında IP başına dakikada 20 istek (geliştirmede 200). Ayar: `RateLimiting:AuthPermitLimit`
- `Result<T>` ve `Error` tipleri: beklenen hatalar istisna değil, sonuç olarak döner. Her hatanın sabit bir `code` değeri var, mobil uygulama bunu çevirir
- Hatalar `ProblemDetails` biçiminde ve `code` alanıyla döner
- Mevcut `/api/v1/shops` ve diğer uçlar aynen çalışmaya devam eder
- `Shop.OwnerId` artık kullanıcı tablosuna bağlı (boş olabilir, demo dükkanlar sahipsiz)

## Yeni uçlar

| Metot | Yol | Yetki | Not |
|---|---|---|---|
| POST | `/api/v1/auth/register` | herkese açık | `email`, `password`, `fullName`, `role` (`Customer` veya `Owner`). 201 döner, giriş de yapılmış olur |
| POST | `/api/v1/auth/login` | herkese açık | 401 `invalid_credentials`, 423 `account_locked` |
| POST | `/api/v1/auth/refresh` | herkese açık | refresh token verilir, yeni ikili döner. 401 `invalid_refresh_token` |
| POST | `/api/v1/auth/logout` | herkese açık | refresh token iptal edilir, 204 |
| GET | `/api/v1/me` | giriş gerekli | token'daki kullanıcı |

Diğer hata kodları: `email_taken` (409), `invalid_role` (400), Identity şifre kodları (`PasswordTooShort`, `PasswordRequiresDigit`, 400).

Token'ı kullanmak için: `Authorization: Bearer <accessToken>`

## Veritabanı

Yeni migration `AddIdentity`: `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `RefreshTokens`, ve `Shops.OwnerId` için yabancı anahtar.

**backend0'dan yükseltme:** Uygulama başlayınca migration'ı kendisi uygular, mevcut `NeNerede` veritabanındaki veri korunur. Geçici bir veritabanında eski şemadan yükselterek denendi.

## Ayarlar

| Ayar | Nerede | Not |
|---|---|---|
| `ConnectionStrings:Default` | `user-secrets` | backend0 ile aynı, tekrar girmen gerekmez (`UserSecretsId` aynı) |
| `Jwt:SigningKey` | geliştirmede `appsettings.Development.json` | **Yalnızca geliştirme anahtarı.** Canlıda ortam değişkeni ile verilmeli (`Jwt__SigningKey`), en az 32 karakter. Verilmezse uygulama başlamaz |
| `Seed:AdminEmail`, `Seed:AdminPassword` | isteğe bağlı, `user-secrets` | İkisi de verilirse ilk açılışta bir Admin hesabı oluşur |

Admin hesabı oluşturmak istersen:

```powershell
dotnet user-secrets set "Seed:AdminEmail" "admin@example.com" --project src/NeNerede.Api
dotnet user-secrets set "Seed:AdminPassword" "<güçlü bir şifre>" --project src/NeNerede.Api
```

## Nasıl çalıştırılır ve denenir

```powershell
cd C:\Users\Meyer\Desktop\MMCClaude\NeNerede\backend1
dotnet run --project src/NeNerede.Api --launch-profile http
```

API sayfası: `http://localhost:5100/scalar/v1`. Çalışan API'yi bir istemci gibi denemek için (test hesapları açar):

```powershell
.\scripts\smoke-test.ps1 -BaseUrl http://localhost:5100
```

Testler: `dotnet test NeNerede.slnx` (37 test)

## Testler

- 13 test backend0'dan (slug, specification, mock'lu servis)
- 18 yeni test: kayıt, rol, çift e-posta, zayıf şifre, giriş, kilitlenme, token imzası ve süresi, refresh döngüsü, süresi dolan token, çalıntı token tespiti, logout, hash saklama
- `scripts/smoke-test.ps1`: 22 kontrol, gerçek HTTP ile

Önemli ders: Kayıt tiplerinde doğrulama özellikleri yapıcı parametresine yazılmalı (`[Required] string Email`). `[property: Required]` yazınca birim testler geçti ama gerçek HTTP isteği 500 verdi. Bu yüzden uçtan uca betik şart.

## Sonradan eklendi (01.12.2026): sürüm başına veritabanı

Bu klasör artık **NeNerede1** veritabanını kullanır. Diğer sürümlerin veritabanlarıyla karışmaz. (Bu klasör dondurulmuştu; bu değişiklik backend0, 1 ve 2'ye tek seferlik uygulandı.)

- Ad `src/NeNerede.Api/appsettings.json` içinde: `"Database": { "Name": "NeNerede1" }`
- Gizli bağlantı dizesi (`user-secrets`) yalnızca sunucu, kullanıcı ve şifre taşır. İçinde `Database=...` varsa ayardaki ad onun **yerine** kullanılır. Aynı gizli bilgi tüm sürümlerde çalışır
- Veritabanı yoksa ilk çalıştırmada oluşturulur, 2 migration (`InitialCreate`, `AddIdentity`) uygulanır ve başlangıç verisi eklenir
- **Silme veya sıfırlama özelliği yok.** Sıfırdan başlamak istersen veritabanını SSMS'ten elle silersin, bir sonraki çalıştırmada yeniden kurulur
- Kod: `Infrastructure/Persistence/DatabaseName.cs` (adı bağlantı dizesine uygular) ve `Infrastructure/DependencyInjection.cs`. Açılış logu artık hangi veritabanının hazır olduğunu yazar
- Yeni testler: `DatabaseNameTests` (6 test). Bu sürümde toplam **37** test

## Bilinen eksikler

- E-posta doğrulama ve şifre sıfırlama yok (e-posta gönderme altyapısı gerekiyor)
- Aynı anda gelen iki yenileme isteği için eşzamanlılık koruması yok
- Hız sınırı tek sunucuda çalışır. Birden çok sunucuda paylaşımlı sayaç gerekir
- Access token iptal edilemez, süresi bitene kadar (15 dk) geçerli kalır. Refresh token iptal edilebilir
- Hâlâ yok: dükkan ekleme ve düzenleme, menü, randevu, abonelik
- Bağlantı için hâlâ `sa` hesabı. Canlıda kısıtlı hesap şart
- Ardalis.Specification paketinin bakım ve lisans durumu henüz kontrol edilmedi

## Sıradaki sürüm

`backend2`: esnaf dükkan yönetimi. `[Authorize(Roles = "Owner")]` ile dükkan oluştur, düzenle, yayınla, çalışma saatleri, sahiplik kontrolü (başkasının dükkanına dokunulamaz) ve slug çakışması (`-2`).
