# 01 – Uygulama Şablonu

## 1. Tek cümle

Esnafın telefonundan yönettiği dijital dükkan: QR menü / fiyat listesi, randevu ve WhatsApp sipariş linki. Rehber (şehir / ilçe / kategori araması) bu dükkanların vitrini olur.

**Neden bu yön:** Boş bir rehber ilk gün kimseye değer vermez. Esnafa hemen işe yarayan bir araç verirsek abone baştan kazanılır, rehber içeriği de kendiliğinden dolar.

## 2. Kullanıcılar

| Rol | Kim | Ne yapar | Hesap gerekir mi |
|---|---|---|---|
| **Müşteri** | Dükkana gelen veya arayan kişi | Menü görür, randevu alır, WhatsApp'tan yazar, dükkan arar | Menü görmek için hayır. Randevu ve favori için evet |
| **Esnaf (Owner)** | Dükkan sahibi | Dükkanını kurar ve yönetir, abonelik öder | Evet |
| **Admin** | Biz | Dükkan onaylar, kategori ve plan yönetir, kötüye kullanımı engeller | Evet |

Önemli: Müşterilerin çoğu **QR ile web sayfasına** gelir, uygulama indirmez. Mobil uygulamayı en çok **esnaf** kullanır (yönetim). Müşteri tarafı uygulamada da vardır (keşfet, randevularım, favoriler) ama ikinci önceliktir.

## 3. Dükkan modülleri (esnafın açıp kapattığı bloklar)

| Modül | Açıklama | MVP |
|---|---|---|
| Profil | Ad, kategori, adres, il/ilçe, telefon, logo, kapak foto, çalışma saatleri | Evet |
| Menü / Fiyat listesi | Bölümler ve kalemler (ad, açıklama, fiyat, foto, stokta var/yok) | Evet |
| WhatsApp linki | `wa.me` linki ve hazır mesaj şablonu | Evet |
| QR kod | Dükkan sayfasına giden QR, yazdırılabilir PDF | Evet |
| Randevu | Hizmetler, süre, çalışma saati, müşteri randevu alır, esnaf onaylar | Evet (basit) |
| Duyuru / kampanya | Dükkan sayfasında kısa duyuru | Sonra |
| İstatistik | QR tarama, sayfa görüntüleme, randevu sayısı | Sonra (sayaç MVP'de tutulur) |
| Yorum / puan | Müşteri yorumu | Sonra |
| Sipariş / ödeme | Menüden online sipariş | Sonra (hedef değil) |

## 4. Mobil uygulama ekranları (React Native)

Tek uygulama, iki mod. Hesabın rolüne göre ana sekmeler değişir.

**Ortak**
- Açılış / giriş / kayıt / şifremi unuttum
- Profil ve ayarlar (dil: TR varsayılan, EN)

**Esnaf modu**
1. **Dükkan kurulumu (onboarding, 3 adım):** bilgiler → kategori ve konum → ilk menü kalemleri. İlk dükkan 5 dakikada yayında olmalı.
2. **Panel:** bugünün randevuları, QR / sayfa görüntüleme sayısı, eksik bilgi uyarısı
3. **Menü yönetimi:** bölüm ve kalem ekle / düzenle / sırala, fotoğraf çek, "bitti" işaretle
4. **Randevular:** bekleyen, onaylanan, geçmiş. Onayla / reddet
5. **Hizmetler ve saatler:** hizmet süresi, çalışma saati, tatil günü
6. **Paylaş:** QR kodu göster, linki kopyala, WhatsApp'a gönder
7. **Abonelik:** mevcut plan, yükseltme (ödeme web'de, bkz. mimari belgesi risk notu)

**Müşteri modu**
1. **Keşfet:** şehir / ilçe / kategori filtresi, metin arama, "yakınımda" (konum izni isteğe bağlı)
2. **Dükkan detayı:** bilgiler, çalışma saati, menü, "Ara", "WhatsApp", "Yol tarifi", "Randevu al"
3. **Randevu al:** hizmet → gün ve saat → onay
4. **Randevularım**, **Favoriler**

## 5. Web (herkese açık sayfalar)

Küçük bir React sitesi. Uygulama gerektirmez, arama motorunda görünür.

- `/{slug}`: dükkan sayfası
- `/{slug}/menu`: QR'ın açtığı menü sayfası (hızlı yüklenmeli, giriş istememeli)
- `/{slug}/randevu`: randevu formu
- Esnaf kayıt ve abonelik ödemesi de buradan yapılır (bkz. mimari belgesi)

## 6. Ana akışlar

**Esnaf kurulumu:** Kayıt → e-posta doğrulama → dükkan kurulumu → menü kalemleri → "Yayınla" → QR ve link üretilir → dükkana asılır.

**Müşteri menü görür:** QR tara → `/{slug}/menu` açılır → "WhatsApp'tan sipariş ver" veya "Ara".

**Randevu:** Müşteri hizmet + saat seçer → durum `Pending` → esnaf bildirimi alır → onaylar → müşteriye bildirim (önce e-posta / push, sonra WhatsApp).

## 7. Planlar (hipotez: fiyatlar doğrulanmadan kesinleşmez)

| | Ücretsiz | Esnaf (~150 TL/ay) |
|---|---|---|
| Dükkan sayfası + rehberde görünme | ✔ | ✔ |
| Menü kalemi | 20'ye kadar | Sınırsız |
| QR kod | ✔ (NeNerede logolu) | ✔ (logosuz, özel renk) |
| Randevu | ✘ | ✔ |
| Fotoğraf | 5'e kadar | 100'e kadar |
| İstatistik | ✘ | ✔ |

Ücretsiz plan, esnafın denemesi ve rehberin dolması için var. Karar: **10 esnafa "ayda 150 TL verir misin?" diye sorulmadan ödeme kodu yazılmaz.**

## 8. MVP sınırı (ilk sürümde YOK)

Online ödeme ile sipariş, sepet, KDV, yorum / puan, çoklu şube, personel hesapları, WhatsApp otomatik mesaj, harita üzerinde arama, reklam. Eski WhatWhere'deki sepet / sipariş / Iyzico kodu bu yüzden taşınmıyor. Sadece abonelik ödemesi için Iyzico sonra eklenir.

## 9. Başarı ölçütü (ilk 3 ay)

- 10 esnaf görüşmesi yapıldı, en az 5'i "öderim" dedi
- 20 gerçek dükkan yayında
- 5 ödeyen abone
- Bir dükkanın kurulum süresi 10 dakikanın altında
