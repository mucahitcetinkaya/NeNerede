# ADR-001: Veritabanı olarak SQL Server

Durum: Önerildi (kullanıcı onayı bekliyor)
Tarih: 2026-11-30

## Bağlam

Veri birbirine bağlı: kullanıcı, dükkan, menü, hizmet, randevu, abonelik. Aynı saate iki randevu alınamaması gibi **tutarlılık (transaction)** gerekiyor. Geliştirme bilgisayarında SQL Server (varsayılan örnek ve LocalDB) kurulu. Proje tek kişilik ve başlangıçta bütçesiz.

## Seçenekler

| Seçenek | Artı | Eksi |
|---|---|---|
| **SQL Server** | Kurulu, EF Core ile çok iyi uyum, .NET iş ilanlarında yaygın, Azure SQL'e geçiş kolay | Canlı barındırma PostgreSQL'den pahalı olabilir |
| PostgreSQL | Ucuz barındırma, bol ücretsiz katman, JSON ve coğrafi sorgular güçlü, iş piyasasında artıyor | Makinede kurulu değil, ek kurulum |
| MySQL | Yaygın, ucuz | Bu proje için belirgin avantajı yok |
| SQLite | Kurulum gerekmez (eski proje bunu kullandı) | Çok kullanıcılı canlı ortam için zayıf |
| MongoDB (NoSQL) | Esnek şema | Veri ilişkisel, transaction ihtiyacı var, gereksiz |

## Karar

**SQL Server.** Kurulu olması, EF Core uyumu ve .NET iş piyasasındaki yaygınlığı. Canlıda Azure SQL (aynı motor, yönetilen) veya duruma göre PostgreSQL değerlendirilir.

## Sonuçlar

- EF Core ile düz LINQ yazılır. Ham SQL ve saklı yordamdan kaçınılır, böylece motor değişikliği ucuz kalır.
- NoSQL ana veri için kullanılmaz. İleride Redis (önbellek, istek limiti) ve arama motoru (dükkan araması büyürse) eklenebilir.
- Eski SQLite verisi (il, ilçe, kategori) SQL Server'a seed olarak taşınır.

## Ne zaman yeniden bakarız

Canlı barındırma maliyeti bütçeyi aşarsa veya PostgreSQL'e özgü bir ihtiyaç (coğrafi arama gibi) doğarsa. Güncel Azure SQL ve PostgreSQL fiyat / ücretsiz katman koşulları o zaman kontrol edilir.
