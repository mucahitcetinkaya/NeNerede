# 07 – Veritabanı nasıl oluşuyor? (code-first, migration, sürüm başına veritabanı)

## 1. Code-first mi, database-first mi?

**Biz code-first kullanıyoruz.** Önce C# sınıflarını yazarız, tabloları onlardan üretiriz. SSMS'te tabloyu elle **oluşturmayız**, SSMS yalnızca bakmak içindir.

| | Code-first (bizim) | Database-first |
|---|---|---|
| Başlangıç noktası | C# sınıfları (`Shop`, `Category`...) | Var olan veritabanı |
| Tablo kim üretir? | EF Core, **migration** ile | Biri elle SQL yazmış |
| Kod kim üretir? | Biz yazarız | Araç tabloya bakıp sınıfı üretir (`dotnet ef dbcontext scaffold`) |
| Ne zaman uygun? | Sıfırdan proje | Eski, hazır, başkasının veritabanı |
| Şemanın geçmişi | Migration dosyalarında (git'te durur) | Genelde yok |

Şirketinde büyük ihtimalle veritabanı-first çalışıyorsunuz (DBA tablo yapar, kod ona uyar). Bu projede veritabanı kodumuzun **yan ürünü**: şema bir yerde unutulmuş değil, `Migrations/` klasöründe versiyonlu.

## 2. Tablolar nasıl oluşuyor: 4 adım

```
1. C# yaz          →  2. Migration üret            →  3. Uygulama açılır          →  4. Tablolar hazır
(Shop.cs, config)     dotnet ef migrations add        MigrateAsync() çalışır         (+ başlangıç verisi)
                      (sen bir kez çalıştırırsın)     (her açılışta kendiliğinden)
```

### Adım 1: C# yazarsın
Örneğin `Shop.cs` içine `public string Name { get; set; }`. Tablo kuralları `Configurations/ShopConfiguration.cs` içinde: `HasMaxLength(200)`, `IsRequired()`, benzersiz indeks vs. Henüz veritabanında **hiçbir şey değişmedi**.

### Adım 2: Migration üretirsin (komut)
```powershell
cd C:\Users\Meyer\Desktop\MMCClaude\NeNerede\backend2
dotnet tool run dotnet-ef migrations add YeniAlanEklendi -p src/NeNerede.Infrastructure -s src/NeNerede.Api -o Persistence/Migrations
```
Araç iki şeyi **karşılaştırır**:
- **Şu anki C# modelin** (sınıflar + configuration'lar)
- **Son migration'ın fotoğrafı** = `AppDbContextModelSnapshot.cs`

Farkı bulur ve bir migration dosyası yazar:

| Dosya | Ne |
|---|---|
| `20261201053811_AddShopWorkingHours.cs` | `Up()`: değişikliği uygula (`CreateTable...`), `Down()`: geri al (`DropTable`) |
| `..._AddShopWorkingHours.Designer.cs` | O anki modelin fotoğrafı (araç kullanır) |
| `AppDbContextModelSnapshot.cs` | **Güncel** model fotoğrafı, bir sonraki karşılaştırma için (araç günceller) |

Migration dosyası **sadece C# kodu**; veritabanı yine hiç değişmedi. Bunları elle düzenlemeyiz. Hatalıysa ve henüz uygulanmadıysa `migrations remove` ile silinir.

SQL'in nasıl göründüğünü görmek istersen:
```powershell
dotnet tool run dotnet-ef migrations script -p src/NeNerede.Infrastructure -s src/NeNerede.Api
```

### Adım 3: Uygulama açılır, migration uygulanır
`DatabaseInitializer.InitializeAsync` içinde `await db.Database.MigrateAsync()` çalışır. Bu çağrı:

1. SQL Server'a bağlanır. **Veritabanı yoksa oluşturur** (`CREATE DATABASE`).
2. Veritabanındaki `__EFMigrationsHistory` tablosuna bakar: "hangi migration'lar zaten uygulandı?"
3. Koddaki migration listesinde **olup tabloda olmayanları** sırayla uygular (`Up()` içindeki SQL çalışır) ve her birini `__EFMigrationsHistory`'ye yazar.

İlk çalıştırmada hepsi uygulanır. İkinci çalıştırmada hepsi zaten kayıtlıdır, **hiçbir şey yapılmaz**. Yeni bir migration eklersen yalnız o uygulanır.

### Adım 4: Başlangıç verisi (seed)
`MigrateAsync`'ten sonra `DatabaseSeeder` çalışır: 81 il ve ilçeler (`cities.json`), 10 kategori, 3 demo dükkan, roller (`Customer`, `Owner`, `Admin`). Her biri önce "tablo boş mu?" diye bakar (`AnyAsync`), doluysa **dokunmaz**. İlçe listesine sonradan bir şey eklesen yeniden yüklenmemesinin nedeni bu (admin sürümünde çözeceğiz).

## 3. Sürüm başına veritabanı (yeni)

| Klasör | Veritabanı | Migration'lar |
|---|---|---|
| backend0 | `NeNerede0` | `InitialCreate` |
| backend1 | `NeNerede1` | `InitialCreate`, `AddIdentity` |
| backend2 | `NeNerede2` | `InitialCreate`, `AddIdentity`, `AddShopWorkingHours` |

Ad nereden geliyor?

```
user-secrets:       Server=...;User Id=...;Password=...        (hepsinde aynı, bir kez girildi)
appsettings.json:   "Database": { "Name": "NeNerede2" }          (her klasörün kendi dosyası)
                              │
                              ▼
Infrastructure\DependencyInjection.cs  →  DatabaseName.Apply(bağlantıDizesi, "NeNerede2")
                              │
                              ▼
"Server=...;User Id=...;Password=...;Initial Catalog=NeNerede2"  → AddDbContext → MigrateAsync
```

Uygulama açılışında log satırında şunu görürsün: `Database NeNerede2 is ready.` Yanlış veritabanına bağlanıp bağlanmadığını buradan anlarsın.

**Silme yok.** Bir veritabanını sıfırlamak için SSMS'te sağ tık → **Delete**, sonra uygulamayı tekrar çalıştır: baştan oluşur. Silerken "Close existing connections" kutusunu işaretle (çalışan bir uygulama açıksa bağlantı tutar).

**Eski `NeNerede` veritabanı** artık hiçbir sürüm tarafından kullanılmıyor. İçinde test verilerin var. İstediğin zaman SSMS'ten silebilirsin; kodla ilgisi yok.

## 4. Sık sorulanlar

**Bir tabloya sütun eklemek istiyorum. Ne yaparım?**
1. `Shop.cs`'e özelliği yaz. 2. Gerekirse `ShopConfiguration`'a kural ekle. 3. `migrations add` komutunu çalıştır. 4. Oluşan migration dosyasını **oku** (ne yapıyor?). 5. Uygulamayı çalıştır, otomatik uygulanır. 6. SSMS'te sütunu gör.

**Migration'ı uyguladıktan sonra yanlış olduğunu fark ettim.** Eski migration'ı değiştirme. Yeni bir migration yaz ("düzeltme"). Çünkü başkasının veritabanında eski halin uygulanmış olabilir.

**Veritabanında tablolar var ama `__EFMigrationsHistory` yok (elle yapılmışsa) ne olur?**
`MigrateAsync` "tablo zaten var" hatası verir. Bu yüzden code-first projede veritabanını elle kurcalamayız.

**Veritabanını silince ne kaybolur?**
Her şey: kullanıcılar, dükkanlar, test verisi. Başlangıç verisi (il, kategori, roller, demo dükkanlar) yeniden yüklenir. Kayıtlı kullanıcılar gelmez.

**Canlıda da açılışta otomatik mi?**
Hayır. Şu an `Program.cs` içinde yalnız Development'ta çalışıyor. Canlıda migration ayrı, kontrollü bir adım olacak (migration betiğini üretip önce test ortamında denemek, yedek almak).

**Visual Studio'da komutlar farklı mı?**
Visual Studio'nun "Package Manager Console"unda `Add-Migration` kullanılır, ama biz yerel araç `dotnet-ef` kullanıyoruz (`dotnet-tools.json`'da kayıtlı), her bilgisayarda aynı sürüm çalışsın diye.

## 5. Kendin dene

1. SSMS'te `NeNerede2` veritabanını sil.
2. Visual Studio'da backend2'yi F5 ile çalıştır. Log'da `Database NeNerede2 is ready.` satırını bul.
3. SSMS'te `NeNerede2` → Tables: `__EFMigrationsHistory` içinde **3 satır** olmalı.
4. `DatabaseInitializer.cs` içindeki `MigrateAsync` satırına breakpoint koy, F10 ile geç, veritabanının o satır bitince oluştuğunu SSMS'ten (yenileyerek) gör.
5. `migrations script` komutuyla üretilen SQL'i oku: `CREATE TABLE [Shops] ...`. C# sınıfından SQL'e giden yolu gör.
