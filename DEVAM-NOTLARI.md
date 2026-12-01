# NeNerede: devam notları

"NeNerede notlarından devam edelim" denirse önce bu dosyayı oku. Son güncelleme: 01.12.2026.

## Proje
Küçük Türk işletmeleri için mobil öncelikli SaaS: QR menü, randevu, WhatsApp sipariş linki, il/ilçe/kategori dükkan rehberi.
Backend: .NET 10, SQL Server, EF Core code-first, Repository + Specification (ADR-004), Identity + JWT (ADR-005). Mobil: React Native (Expo), sonra.
Kullanıcı yazılıma yeni değil, bu mimariye ve tasarım desenlerine yeni. Amaç ezber değil öğrenme; kendini projeyi yazabilir/anlatabilir hale getirmek.

## Çalışma yöntemi
- Sürüm klasörleri `backend0`, `backend1`, `backend2`... Her adım bir öncekinin kopyasında yapılır, eski klasör dondurulur.
- Her sürümde: `SURUM-NOTU.md`, `PROJE-REHBERI.md`, `YENIDEN-KURULUM.md`, `README.md`, `DEBUG{N}.md`. Ayrıntı: `SURUMLER.md`.
- Her sürümün kendi veritabanı var: NeNerede0/1/2 (`Database:Name`, appsettings). Silme özelliği YOK, kullanıcı SSMS'ten elle siler.
- `src` altında bütün sınıf/metotların üstünde Türkçe `///` açıklaması var; kodu değiştirirken güncelle.
- Kullanıcı kod yazarak değil debug ederek öğreniyor (Visual Studio 2026). Ben programı çalıştırmıyorum; ne yapacağını söylüyorum. `backend0_DEV` fikri pas geçildi.

## Durum
- backend0 (iskelet, il/ilçe/kategori/dükkan listesi): bitti, 19 test.
- backend1 (kimlik, JWT, refresh token, roller): bitti, 37 test.
- backend2 (esnaf dükkan yönetimi, sahiplik, slug, çalışma saatleri): bitti, 61 test, 49 smoke kontrolü. Güncel.
- `backend0/DEBUG0.md` hazır (D0-D8). Kullanıcı henüz D0'a başlamadı.
- Öğrenme belgeleri: `docs/05-OGRENME-REHBERI.md`, `06-PROGRAM-CS-TURU.md`, `07-VERITABANI-NASIL-OLUSUR.md`, `08-TEMEL-KAVRAMLAR.md`.

## Git ve çalışma ortamları
- GitHub: `https://github.com/mucahitcetinkaya/NeNerede` (PRIVATE). İlk commit atıldı, `main` dalı. Git kullanıcı adı `mucahitcetinkaya`.
- Bu bilgisayarda Windows başka bir GitHub hesabını (`MucahitCetinkayaMeyer`) hatırlıyor. Bu yüzden uzak adres kullanıcı adıyla yazıldı: `https://mucahitcetinkaya@github.com/mucahitcetinkaya/NeNerede.git`. Push/clone 403 verirse kullanıcı adının adreste olduğunu kontrol et.
- Ofis ve ev: evde `git clone`, sonra her oturum başında `git pull`, sonunda `git add .` / `git commit` / `git push`. Claude sohbet geçmişi GitHub'a gitmez; devam notları bu dosyadadır. Evde yeni sohbette: "DEVAM-NOTLARI.md ve SURUMLER.md dosyalarını oku, NeNerede'ye devam edelim."
- Kullanıcı Git'e yeni; komutları tek tek ve ne yaptığını açıklayarak ver.

## Sıradaki adımlar
1. Temel kavramlar belgesi YAZILDI: `docs/08-TEMEL-KAVRAMLAR.md` (restoran benzetmesi, HTTP/URL, interface/abstract/generic/DI/Specification/record, backend0 dosya haritası). `DEBUG0.md` başında ona yönlendirme var. Kullanıcıdan hangi kelimelerin hâlâ belirsiz kaldığını sor.
2. Kullanıcı DEBUG0.md D0..D8'i Visual Studio'da yapar, takıldığı yeri sorar. Bitince `backend1/DEBUG1.md`, sonra backend2.
3. İsteğe bağlı: `docs/08-MUSTERI-VE-KARAR-REHBERI.md` (müşteriden yapı alırken sorulacak sorular, teknoloji seçim kriterleri).
4. Sonra backend3: Admin uçları (kategori ekle/düzenle/pasifleştir, il/ilçe ekle, dükkan askıya al), "yoksa ekle" seed'leri, Admin olmayana 403 testi; öğretici yazım tarzıyla. Sonra mobile0 (Expo + TypeScript; Node 26 uyumu kontrol edilecek), backend4 menü/fotoğraf.

## Kullanıcıya anlatılanlar (özet)
- Katmanlar: Api = garson, Application = aşçıbaşı (kurallar + ihtiyaç duyduğu arayüzler), Domain = menü tanımı, Infrastructure = depocu/depo. Bağımlılık: Api→Application+Infrastructure, Application→Domain, Infrastructure→Application+Domain, Domain→yok.
- İstek yolu: Controller → Service → Specification (sipariş fişi, SQL değil) → EfRepository → SQL Server. "Uç" = endpoint (adres + HTTP metodu).
- URL: base URL `http://localhost:5100`, endpoint `/api/v1/shops`, query `?districtId=5`, route parametresi `{cityId}`.
- HTTP: GET oku, POST oluştur/gönder, PUT güncelle, DELETE sil.

## Açık konular
Admin uçları yok; il/ilçe/kategori API'den eklenemiyor; slug yarış durumu 500 verir; dükkan sınırı yok; gece vardiyası yok; e-posta doğrulama/şifre sıfırlama yok; `sa` hesabı kullanılıyor; Ardalis.Specification bakım/lisans kontrol edilmedi; ADR-001/003 "önerildi"; Git kurulu değil (Git/GitHub önerildi, cevaplanmadı).
