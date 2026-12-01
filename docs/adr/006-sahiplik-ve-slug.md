# ADR-006: Sahiplik kontrolü ve dükkan slug'ı

Durum: Kabul edildi
Tarih: 2026-12-01

## Bağlam

Esnaf kendi dükkanını yönetir. Başka bir esnafın dükkanını görmemeli, değiştirmemeli. Dükkanın herkese açık adresi (`/shops/{slug}`) QR kodlara basılacak, paylaşılacak, bu yüzden değişmemeli.

## Seçenekler

**Sahiplik:**

| Seçenek | Artı | Eksi |
|---|---|---|
| Önce dükkanı bul, sonra sahibini karşılaştır, başkasınınsa 403 | Hata mesajı net | Dükkanın var olduğunu herkese gösterir (numaralar denenerek keşfedilir) |
| Sorguda sahibi de filtrele, bulunamazsa 404 | Var olup olmadığı sızmaz, tek sorgu, unutması zor | Esnaf "yetkin yok" yerine "yok" görür |
| Yalnız `[Authorize(Roles)]` | Kolay | Rol kontrolü sahiplik kontrolü değildir, başkasının dükkanına erişilir |

**Slug değişimi:**

| Seçenek | Artı | Eksi |
|---|---|---|
| Ad değişince slug da değişir | Adres hep güncel | Basılı QR ve paylaşılan bağlantılar kırılır |
| Slug ilk üretimden sonra sabit | Bağlantılar kalıcı | Ad değişince adres eski adı taşıyabilir |

## Karar

1. **Sahiplik sorgunun parçasıdır.** `ShopOfOwnerSpec(shopId, ownerId)` hem kimliği hem sahibi süzer. Başkasının dükkanı ve olmayan dükkan aynı `404 shop_not_found` cevabını alır. Esnaf kimliği her zaman token'daki `sub` değerinden gelir, istek gövdesinden asla.
2. **Rol kontrolü ayrıca** `[Authorize(Roles = "Owner")]` ile yapılır (müşteri 403 alır). İkisi birbirinin yerine geçmez.
3. **Slug yalnız oluşturulurken üretilir** ve sonra değişmez. Çakışmada `-2`, `-3` eklenir. Silinmiş dükkanın slug'ı da dolu sayılır, çünkü veritabanı sütunu benzersizdir ve eski bağlantı başka dükkana açılmamalı.
4. Durdurulmuş (`Suspended`) dükkanı esnaf yayınlayamaz ve geri alamaz: `403 shop_suspended`.

## Sonuçlar

- Başkasının dükkanına erişmeyi denemek hiçbir bilgi sızdırmaz. Her yeni esnaf ucu aynı spec'i kullanmalı (menü, hizmet, randevu uçları dahil), bu bir kural.
- Eşzamanlı iki istek aynı slug'ı üretirse veritabanı benzersiz indeksi ikincisini reddeder (500). Şimdilik kabul edildi, nadir. Gerekirse yeniden deneme eklenir.
- Ad değişince adres eski adı taşıyabilir. İleride esnaf isterse "slug değiştir" ayrı, bilinçli bir işlem olarak eklenir (eski adres yönlendirmesiyle).

## Ne zaman yeniden bakarız

Esnafın birden çok çalışanı (personel hesabı) olursa sahiplik "kullanıcı bu dükkanın üyesi mi" sorusuna döner. Admin uçları eklenince "başkasının dükkanı" kuralının istisnası (Admin hepsini görür) ayrıca tasarlanır.
