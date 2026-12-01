# 03 – Desenler, Bağımlılık Kuralları ve Araçlar

Proje hedefleri: **kendini geliştirmek, canlıya almak, para kazanmak, yurtdışı için yeni şeyler öğrenmek.** Aşağıdaki her seçim bu dört hedeften en az birine bağlanır.

## 1. Design pattern kaç tane?

| Grup | Sayı | Örnek | Çözdüğü soru |
|---|---|---|---|
| GoF (klasik) | 23 (Creational 5, Structural 7, Behavioral 11) | Factory, Adapter, Strategy | Nesneyi nasıl üretir, bağlar, konuştururum? |
| Mimari desenler | Onlarca | MVC, MVVM, Clean / Onion / Hexagonal, CQRS | Kodun büyük parçaları nasıl ayrılır? |
| Kurumsal desenler | Onlarca | Repository, Unit of Work, DTO, Specification | Veri ve iş mantığı nasıl taşınır? |
| Dağıtık / bulut | Onlarca | Retry, Circuit Breaker, Saga, Outbox | Servisler hata verince ne olur? |

Hepsini ezberleme. Yurtdışı mülakatlarında sık çıkanlar: **Strategy, Factory, Adapter, Observer, Decorator, Singleton (ve tehlikeleri), Repository, Dependency Injection, SOLID.**

**Kural:** Pattern'i önceden seçme. "Kodumda hangi acıyı çekiyorum?" diye sor, acı çıkınca ilgili pattern'i ekle.

### Bu projede kullanılacak desenler (gerçek ihtiyaçtan)

| Desen | Nerede | Neden |
|---|---|---|
| Strategy | Abonelik planı limitleri (Ücretsiz / Esnaf) | Plan eklenince `if/else` büyümez |
| Adapter | Iyzico ödemesi, dosya depolama, e-posta | Sağlayıcı değişince iş mantığı değişmez |
| Factory | Bildirim kanalı (e-posta, push) | Kanal türüne göre nesne üretimi |
| Dependency Injection | Her yerde | Test edilebilirlik |
| Options | Ayarlar (`IOptions<T>`) | Anahtarlar kodda durmaz |

Veri erişimi için **Repository + Specification** kullanılır, bkz. [ADR-004](adr/004-repository-specification.md).

## 2. Backend katman bağımlılıkları

```
        NeNerede.Api  ───────────────┐ (yalnızca başlangıçta DI kaydı)
             │                       ▼
             ▼              NeNerede.Infrastructure
     NeNerede.Application  ◄──────────┘
             │
             ▼
       NeNerede.Domain   (hiçbir şeye bağlı değil)
```

Kurallar:

1. Oklar hep içeriye, yani Domain'e doğru gider.
2. **Domain** hiçbir pakete ve projeye bağlı olmaz (EF Core, ASP.NET yok).
3. **Application** iş akışlarını ve arayüzleri (`IFileStorage`, `IEmailSender`, `IPaymentProvider`) tanımlar. Uygulamaları yazmaz.
4. **Infrastructure** bu arayüzleri uygular (EF Core, disk, Iyzico, SMTP).
5. **Api** sadece HTTP'yi bilir: istek al, Application'ı çağır, yanıt dön. İş mantığı controller'a yazılmaz.
6. Entity (`Domain`) API'den dışarı dönmez. Yanıtlar `*Response` DTO'larıdır.
7. Arayüz katmanlarına ait tipler (`SelectListItem` gibi) Application ve Domain'e giremez. Eski projedeki hata buydu.

Bu kuralları ileride bir mimari testle (ArchUnitNET veya NetArchTest) otomatik doğrulamak mümkün. Yurtdışı için iyi bir ek.

## 3. MVC ve alternatifleri

MVC, **arayüz katmanını** düzenleyen bir desen: Model (veri), View (ekran), Controller (isteği karşılayan). Eski WhatWhere projesi MVC + katmanlı mimariydi: View'u sunucu HTML olarak üretiyordu.

Yeni projede ekranı **React Native** çizer. Sunucu sadece JSON verir. API'deki `Controller` sınıfı MVC'nin "C" kısmına benzer ama View yoktur.

| Alternatif | Ne yapar | NeNerede için |
|---|---|---|
| Razor Pages | Sayfa başına tek dosya, MVC'den sade | Sunucu tarafı sayfa üretecekseydik. Mobil şart olduğu için hayır |
| Blazor | Tarayıcıda C# | Mobil için React Native gerekli. İkinci ön yüz teknolojisi yük |
| MVVM | WPF / MAUI kalıbı | React Native seçildi, gerekmez |
| Minimal API | Controller yerine kısa endpoint | Küçük API'ye uygun. Büyüyünce controller daha düzenli |
| **API + React Native / React (seçilen)** | Sunucu veri, istemci ekran | Mobil şart, aynı API'yi web ve mobil kullanır |

## 4. Araç ve yöntem tablosu

| Alan | Seçim | Hedef |
|---|---|---|
| Dil ve çatı | C#, .NET 10, ASP.NET Core Web API | Yurtdışı (.NET işleri), mevcut bilgi |
| Mobil | React Native + Expo + TypeScript | Mobil şart. TypeScript yurtdışında standart |
| Veri erişimi | EF Core 10 | Öğrenme + hız. Ham SQL'i de ayrıca öğren |
| Veritabanı | SQL Server (geliştirme) | Bkz. [ADR-001](adr/001-veritabani-sql-server.md) |
| Kimlik | ASP.NET Identity + JWT + refresh token | Mülakatta token tabanlı kimlik sorulur |
| Doğrulama | FluentValidation | Temiz kod |
| Test | xUnit, Testcontainers | Test yazan geliştirici ayrışır |
| Loglama | Serilog | Canlıda hata bulmak |
| API belgesi | OpenAPI / Swagger | Mobil istemci tipleri buradan üretilir |
| Sürüm kontrolü | Git + GitHub, `main` + kısa dallar, Conventional Commits | GitHub profili portföydür |
| CI | GitHub Actions (build + test) | Yurtdışı + canlıya güven |
| Docker | Faz 4'te API için Dockerfile | Yurtdışı mülakat, taşınabilir canlı ortam |
| İş takibi | GitHub Projects (Kanban) | Tek kişide bile planlı çalışma |
| Karar kaydı | `docs/adr/` | Öğrenme + mülakatta anlatabilmek |
| Editör ve araçlar | Visual Studio veya VS Code, SSMS veya Azure Data Studio, Bruno veya Postman | |
| Mobil yayın | Expo EAS Build, Expo Go ile test | Mağaza hesapları ayrıca ücretlidir |
| Canlı barındırma | Başta ucuz: Azure App Service düşük katman veya küçük VPS | Gelir gelmeden maliyeti düşük tut |
| Ödeme | Iyzico (web'de, barındırılan form) | Kart bilgisi sunucudan geçmez |

Güncel fiyatlar ve ücretsiz katman koşulları canlıya çıkarken ilgili sağlayıcının sayfasından kontrol edilir.

## 5. Çalışma yöntemi

- **Dikey dilim:** Her özellik küçük bir bütün olarak biter: API ucu + test + ekran. Yarım kalmış katmanlar birikmez.
- **Diller:** Kod, README ve commit mesajları İngilizce. Arayüz Türkçe.
- **Portföy hazırlığı:** Çalışan bir demo bağlantısı, kısa ekran videosu, temiz commit geçmişi ve test + CI rozeti. Mülakatta kodun kendisinden daha çok iş görür.
- **Karar yaz:** Önemli her teknoloji kararı için `docs/adr/` altına yarım sayfalık bir dosya.
