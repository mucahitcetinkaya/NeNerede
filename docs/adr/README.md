# Architecture Decision Records (ADR)

Her önemli teknoloji kararı için bir dosya. Biçim:

```
# ADR-NNN: Karar başlığı
Durum: Kabul edildi | Önerildi | Yerine yenisi geldi
Tarih
Bağlam: Hangi sorunu çözüyoruz? Kısıtlar neler?
Seçenekler: Değerlendirilenler ve kısa artı / eksi
Karar: Seçilen ve nedeni
Sonuçlar: Kazanılanlar ve katlanılan bedeller
Ne zaman yeniden bakarız: Kararı değiştirecek koşul
```

Karar değişirse eski dosya silinmez, durumu "Yerine yenisi geldi" yapılır ve yeni ADR açılır.

## Liste

- [ADR-001](001-veritabani-sql-server.md) – Veritabanı: SQL Server
- [ADR-002](002-dogrudan-dbcontext.md) – Veri erişimi: doğrudan DbContext (yerine ADR-004 geldi)
- [ADR-003](003-abonelik-odemesi-webde.md) – Abonelik ödemesi: web'de
- [ADR-004](004-repository-specification.md) – Veri erişimi: Repository + Specification (kabul edildi)
- [ADR-005](005-kimlik-identity-jwt.md) – Kimlik: Identity + JWT + dönen refresh token (kabul edildi)
- [ADR-006](006-sahiplik-ve-slug.md) – Sahiplik kontrolü (404) ve sabit slug (kabul edildi)
