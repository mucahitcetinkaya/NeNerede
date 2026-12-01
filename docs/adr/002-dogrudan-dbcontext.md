# ADR-002: Veri erişimi için doğrudan DbContext (genel Repository yok)

Durum: Yerine yenisi geldi ([ADR-004](004-repository-specification.md)). Hiç kabul edilmeden değiştirildi, kayıt öğrenme amacıyla duruyor.
Tarih: 2026-11-30

## Bağlam

Eski WhatWhere projesi `IGenericRepository` + her varlık için repository + `Manager` servis yapısını kullandı. Yaşanan acı: her yeni sorgu (`GetFilteredShops`, `GetCategoriesByCityId`...) repository arayüzüne, uygulamasına ve servise ayrı ayrı eklendi. Arayüz tipleri (`SelectListItem`) veri katmanına sızdı.

EF Core `DbContext` zaten Repository ve Unit of Work davranışını sağlar. Yeni projede tek veritabanı ve EF Core kullanılacak.

## Seçenekler

| Seçenek | Artı | Eksi |
|---|---|---|
| **Doğrudan DbContext (servislerde)** | En az kod, EF'in tüm gücü (Include, projection, filtre) | Servis EF'e bağımlı, test için gerçek veritabanı gerekir |
| Repository + Unit of Work | Katman net, mock'lamak kolay | Fazla kod, EF'in üstüne aynı işi yapan kabuk |
| Specification | Sorgu mantığı tekrar kullanılır | Öğrenme ve kurulum maliyeti |
| CQRS (MediatR) | Büyük projede düzenli | Bu ölçekte gereksiz karmaşıklık |

## Karar

Servisler `DbContext`'i doğrudan kullanır. Birden çok yerde tekrar eden karmaşık sorgular için ayrı **sorgu sınıfları** yazılır. Testler SQLite in-memory veya Testcontainers ile **gerçek veritabanına** karşı yapılır.

Bu karar bir tercihtir, Repository yanlış değildir. Pattern kararı geri alınabilir: servisler arayüz arkasında olduğu için ileride Repository eklemek saatler sürer.

## Sonuçlar

- Daha az dosya, daha hızlı geliştirme.
- Servis testleri veritabanı gerektirir (biraz yavaş, daha gerçekçi).
- Repository, Unit of Work ve Specification desenlerini öğrenmek istersek bir özellikte bilinçli olarak uygulayıp bu ADR'ye not düşeriz.

## Ne zaman yeniden bakarız

Veri kaynağı birden fazla olursa, aynı sorgular çok yerde tekrarlanır ve sorgu sınıfları yetmezse veya ekip büyüyüp katman kuralları katılaşırsa.
