# Sürümler

Her adım yeni bir klasörde yapılır. Önceki klasör **dondurulur** ve içindeki `SURUM-NOTU.md` o ana kadar ne yapıldığını anlatır.

Çalışma şekli:

1. Son sürüm klasörü kopyalanır (`backend0` → `backend1`).
2. Değişiklikler yeni klasörde yapılır.
3. İş bitince yeni klasöre `SURUM-NOTU.md` yazılır, bu dosyadaki tablo güncellenir.
4. Eski klasöre dokunulmaz.

## Her sürümde bulunacak üç belge

| Dosya | Kim için | İçerik |
|---|---|---|
| `SURUM-NOTU.md` | herkes | Bu sürümde ne yapıldı, neyi doğruladık, bilinen eksikler |
| `PROJE-REHBERI.md` | **sen** (okuyup anlamak için) | Klasör yapısı, katman bağımlılıkları, NuGet paketleri, tablolar, isteğin kodda yolculuğu, dosya/metot sözlüğü, sözlük |
| `YENIDEN-KURULUM.md` | **yapay zekâ** (sıfırdan kurdurmak için) | Kök dosyalar, paket sürümleri, her dosyanın davranışı, komutlar, beklenen test sayısı, tuzaklar |

Bunlara ek olarak her sürüm için bir **`DEBUG{N}.md`** yazılır (örn. `backend0/DEBUG0.md`): önce sürümün haritası ("nerden nereye"), sonra Visual Studio'da adım adım debug adımları. Öğrenme sırası: debug0 bitmeden debug1'e geçilmez.

**Kod yorumları:** `src` altındaki bütün sınıf ve metotların üstünde Türkçe `///` açıklaması bulunur (ne yapar, neden var, kim çağırır). Kodu değiştirirken açıklamayı da güncelle.

Bir sürüm bitmeden bu üç belge güncellenmiş olmalı. Yeni sürüm klasörüne kopyalanan eski belgeler önce yeni duruma göre düzeltilir.

Kopyalarken `bin` ve `obj` klasörleri alınmaz. Gizli bağlantı bilgisi (`user-secrets`) klasöre değil bilgisayara bağlıdır ve aynı `UserSecretsId` ile tüm sürümlerde ortaktır. **Veritabanı ise sürüme özeldir:** backend0 → `NeNerede0`, backend1 → `NeNerede1`, backend2 → `NeNerede2` (ad, her klasörün `src/NeNerede.Api/appsettings.json` dosyasında `Database:Name`). Böylece sürümlerin tabloları birbirine karışmaz. Veritabanı yoksa ilk çalıştırmada kendisi oluşur. Silme özelliği yoktur, silmek istersen SSMS'ten elle silersin.

## Backend

| Klasör | Tarih | Özet | Not |
|---|---|---|---|
| backend0 ([not](backend0/SURUM-NOTU.md), [rehber](backend0/PROJE-REHBERI.md), [kurulum](backend0/YENIDEN-KURULUM.md)) | 30.11.2026 | İskelet, il / ilçe / kategori / dükkan listesi, otomatik veritabanı kurulumu | dondurulmuş |
| backend1 ([not](backend1/SURUM-NOTU.md), [rehber](backend1/PROJE-REHBERI.md), [kurulum](backend1/YENIDEN-KURULUM.md)) | 30.11.2026 | Kimlik: Identity, JWT, refresh token, roller, kilitlenme, hız sınırı | dondurulmuş |
| backend2 ([not](backend2/SURUM-NOTU.md), [rehber](backend2/PROJE-REHBERI.md), [kurulum](backend2/YENIDEN-KURULUM.md)) | 01.12.2026 | Esnaf dükkan yönetimi: oluştur, düzenle, çalışma saatleri, yayınla, sil, sahiplik kontrolü, benzersiz slug, herkese açık dükkan sayfası | **güncel** |

## Mobil

Henüz yok.
