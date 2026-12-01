# ADR-005: Kimlik doğrulama için ASP.NET Core Identity + JWT + dönen refresh token

Durum: Kabul edildi
Tarih: 2026-11-30

## Bağlam

Üç kullanıcı türü var: müşteri, esnaf ve admin. İstemci bir **mobil uygulama** (React Native) ve küçük bir web sitesi. Esnaf yalnızca kendi dükkanını değiştirebilmeli. Proje tek kişilik, bütçesiz ve yurtdışı mülakatlarında anlatılabilir olmalı.

Eski projede çerez tabanlı Identity vardı. Çerez, tarayıcı için uygun ama mobil uygulamada sorunlu. Eski ayarlarda çerez 3 dakika, kilitlenme eşiği 300 deneme gibi geliştirme değerleri kalmıştı.

## Seçenekler

| Seçenek | Artı | Eksi |
|---|---|---|
| **Identity + kendi JWT'miz + refresh token** | Tam kontrol, ücretsiz, tek veritabanı, öğrenme değeri yüksek | Güvenlik ayrıntılarını biz yazarız ve sürdürürüz |
| Identity API uç noktaları (`MapIdentityApi`) | Çok az kod | Hazır akışa bağlısın, hata kodlarını ve rol seçimini özelleştirmek zor, yurtdışı mülakat için öğretici değil |
| Çerez tabanlı oturum | Basit | Mobil uygulama için uygun değil |
| Harici sağlayıcı (Auth0, Keycloak, Entra External ID vb.) | Güvenlik işi dışarıda, sosyal giriş hazır | Ek maliyet veya işletme yükü, kullanıcı sayısı arttıkça fiyat. Fiyatlar doğrulanmadı |

## Karar

**ASP.NET Core Identity + kısa ömürlü JWT access token + tek kullanımlık refresh token.**

- Access token 15 dakika, imza HS256, içinde kullanıcı kimliği ve roller.
- Refresh token rastgele 64 bayt, 30 gün. Veritabanında yalnızca SHA-256 özeti. Her kullanımda yenisi verilir, eskisi iptal edilir.
- İptal edilmiş bir refresh token tekrar gelirse o kullanıcının tüm oturumları kapatılır (çalıntı token koruması).
- Kimlik mantığı `Application`'da `IAuthService` arayüzüyle tanımlı, `Infrastructure`'da uygulanır. `Domain` Identity paketini bilmez.
- Hatalar istisna değil `Result<T>` ile döner, her hatanın istemcinin çevirebileceği sabit bir `code` değeri var.
- Kayıtta yalnızca `Customer` ve `Owner` seçilebilir. `Admin` yalnızca ayardan tohumlanır.
- Mobilde token'lar güvenli depolamada (Expo SecureStore) tutulacak.

## Sonuçlar

- Access token iptal edilemez, süresi bitene kadar geçerlidir. Kabul edilen risk: kısa ömür.
- Bir kullanıcının kötü niyetli tekrar kullanımı yerine ağ hatası yüzünden aynı refresh token'ı iki kez göndermesi, oturumun kapanmasına ve yeniden girişe neden olur. Mobil istemci yenilemeyi tek seferde ve sıraya koyarak yapmalı.
- Canlıda `Jwt:SigningKey` ortam değişkeniyle verilmeli, kodda veya depoda durmamalı. Geliştirme anahtarı yalnızca geliştirme ayarında.
- E-posta doğrulama ve şifre sıfırlama için e-posta altyapısı gerekiyor, sonraki sürüme kaldı.
- Harici sağlayıcıya geçmek istersek `IAuthService` arkasında değiştirilebilir.

## Ne zaman yeniden bakarız

Sosyal giriş (Google, Apple) gerekirse, kullanıcı sayısı veya güvenlik gereksinimi (iki adımlı doğrulama, denetim kaydı) kendi çözümümüzün bakım yükünü aşarsa, ya da mobil mağaza politikaları (Apple ile giriş zorunluluğu gibi) buna yol açarsa. Mağaza kuralları doğrulanmadı.
