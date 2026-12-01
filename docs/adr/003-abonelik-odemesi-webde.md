# ADR-003: Abonelik ödemesi web'de, mobil uygulamada değil

Durum: Önerildi (mağaza kuralları yayından önce doğrulanacak)
Tarih: 2026-11-30

## Bağlam

Gelir modeli esnafın aylık aboneliği. Mobil uygulama (React Native) mağazalara çıkacak. Apple ve Google, uygulama içinde satılan dijital içerik ve abonelikler için kendi ödeme sistemlerini isteyebilir. Bu kuralların ayrıntıları ve komisyon oranları zamanla değişir, burada doğrulanmadı.

Ayrıca eski projede kart bilgisi kendi formumuzda toplanıyordu. Bu hem güvenlik hem uyum riski.

## Seçenekler

| Seçenek | Artı | Eksi |
|---|---|---|
| **Ödeme web'de, uygulama yalnızca giriş yapar** | Mağaza ödeme kuralından ve komisyondan kaçınma ihtimali, tek ödeme akışı | Kullanıcıyı uygulamadan web'e yönlendirmek gerekir. Mağaza kuralları buna izin vermeyebilir, doğrulanmalı |
| Uygulama içi satın alma (Apple / Google) | Mağaza kurallarıyla uyumlu | Komisyon, iki ayrı entegrasyon, karmaşık |
| Kendi formumuzda kart toplamak | Yok | Güvenlik ve uyum riski. Asla yapılmaz |

## Karar

Abonelik ödemesi **web'de**, Iyzico'nun barındırılan ödeme formuyla yapılır. Mobil uygulama plan durumunu gösterir ve giriş yapar. Kart bilgisi sunucumuzdan geçmez.

## Sonuçlar

- Mağazaya çıkmadan önce Apple ve Google'ın güncel kuralları okunur. Uygulama içinden ödeme sayfasına yönlendirme politikası ayrıca kontrol edilir.
- `IPaymentProvider` arayüzü (Adapter) arkasında Iyzico uygulanır. Başka sağlayıcıya geçmek kolay olur.
- Anahtarlar `user-secrets` ve ortam değişkenlerinde tutulur, kodda olmaz.

## Ne zaman yeniden bakarız

Mağaza kuralları yönlendirmeye izin vermezse, kullanıcı dönüşüm oranı web ödemesinde çok düşerse veya aboneliğin büyük kısmı mobilden gelmeye başlarsa.
