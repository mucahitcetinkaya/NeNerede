# ADR-004: Veri erişimi için Repository + Specification

Durum: Kabul edildi
Tarih: 2026-11-30
Yerine geçtiği: [ADR-002](002-dogrudan-dbcontext.md)

## Bağlam

Eski WhatWhere projesinde her yeni sorgu `IShopRepository` arayüzüne, uygulamasına ve servise ayrı ayrı eklendi. Arayüz büyüdü, sorgular birbirinin kopyası oldu, arayüz tipleri (`SelectListItem`) veri katmanına sızdı.

Proje hedefleri: öğrenmek, sürdürülebilir ve bilinen bir yapı kurmak, yurtdışı mülakatlarında anlatabilmek. Microsoft'un referans uygulaması `eShopOnWeb` aynı sorunu `IRepository<T>` + Specification ile çözüyor. Kod yerel olarak incelendi.

## Seçenekler

| Seçenek | Artı | Eksi |
|---|---|---|
| Doğrudan DbContext | En az kod | Sorgular servislerde dağınık, test için veritabanı gerekir |
| Sade Repository (her varlığa özel metotlar) | Katman net | Eski projedeki şişme tekrarlanır |
| **Repository + Specification** | Repository sabit kalır, her sorgu adı olan küçük sınıf, test edilebilir, standart referans var | Ek kavram (Spec), `Ardalis.Specification` paketine bağımlılık |

## Karar

**Repository + Specification.**

- `Application` katmanında genel `IRepository<T>` arayüzü bulunur. Sorgular `Specification<T>` sınıflarıdır (`Application/<Özellik>/Specifications/`).
- `Infrastructure` katmanında tek bir `EfRepository<T>` EF Core `DbContext`'i kullanarak bu arayüzü uygular.
- Basit ID ile getirme gibi işlerde Spec gerekmez, repository'nin hazır metotları kullanılır.
- Raporlama ve karmaşık projection sorguları Spec'e sığmazsa ayrı bir **sorgu servisi** yazılır (eShop'taki `BasketQueryService` gibi).
- Servis testlerinde `IRepository<T>` mock'lanır. Spec'ler ayrı küçük testlerle doğrulanır.

## Sonuçlar

- Yeni sorgu = yeni Spec dosyası. Repository dosyaları değişmez.
- `Ardalis.Specification` paketine bağımlılık oluşur. Paketin bakım durumu ve lisansı kullanmadan önce kontrol edilir. Sorun çıkarsa Spec mantığı kendi kodumuza alınabilir (arayüz arkasında olduğu için geçiş mümkün).
- `Application` katmanı EF Core'u bilmez, yalnızca arayüzleri ve Spec'leri tanır.
- Katman şablonu için bkz. [04-KATMAN-SABLONU.md](../04-KATMAN-SABLONU.md), seçenek B.

## Ne zaman yeniden bakarız

Spec sınıfları basit sorgular için gereksiz yük olmaya başlarsa, paket bakımsız kalırsa veya ekip büyüyüp başka bir sorgu yaklaşımı (CQRS gibi) gerekirse.
