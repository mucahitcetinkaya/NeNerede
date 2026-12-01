using System.Text;

namespace NeNerede.Domain.Common;

/// <summary>
/// Türkçe metni adreste (URL) kullanılabilecek kısa ada çevirir.
/// Dükkan sayfasının adresi ve QR kod bu adı kullanır: 'Ümraniye Berberi' -> 'umraniye-berberi'.
/// Saf mantıktır: veritabanını ve web'i bilmez, bu yüzden hızlı test edilir (SlugTests).
/// </summary>
public static class Slug
{
    /// <summary>
    /// Metni slug'a çevirir.
    /// Kurallar: Türkçe harfler (ı İ ö ü ş ç ğ) latin karşılığına çevrilir, her şey küçük harf olur,
    /// harf ve rakam dışındaki karakterler tek bir '-' olur, baştaki ve sondaki '-' atılır.
    /// Boş veya sadece boşluk olan metin verilirse ArgumentException fırlatır.
    /// Kim çağırır: Category.Create, DatabaseSeeder (demo dükkanlar), BaseFor.
    /// </summary>
    public static string From(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var builder = new StringBuilder(text.Length);
        var lastWasDash = true;

        foreach (var ch in text)
        {
            var mapped = ch switch
            {
                'ı' or 'İ' or 'I' => 'i',
                'ö' or 'Ö' => 'o',
                'ü' or 'Ü' => 'u',
                'ş' or 'Ş' => 's',
                'ç' or 'Ç' => 'c',
                'ğ' or 'Ğ' => 'g',
                _ => char.ToLowerInvariant(ch)
            };

            if (mapped is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                builder.Append(mapped);
                lastWasDash = false;
            }
            else if (!lastWasDash)
            {
                builder.Append('-');
                lastWasDash = true;
            }
        }

        return builder.ToString().TrimEnd('-');
    }

    /// <summary>
    /// '-2', '-3' gibi numara eklenmeden önceki slug'ı verir.
    /// From boş sonuç verirse (örneğin ad '!!!') 'dukkan' döner. 200 karakterden uzunsa kesilir,
    /// çünkü veritabanı sütunu 220 karakterdir ve sona '-123' gibi bir ek gelebilir.
    /// </summary>
    public static string BaseFor(string text)
    {
        var baseSlug = From(text);
        if (baseSlug.Length == 0)
        {
            return "dukkan";
        }

        // The column holds 220 characters. Leave room for a "-123" suffix.
        return baseSlug.Length > 200 ? baseSlug[..200].TrimEnd('-') : baseSlug;
    }

    /// <summary>
    /// Kimsenin kullanmadığı bir slug üretir: önce 'ali-berber', doluysa 'ali-berber-2', 'ali-berber-3'...
    /// taken: veritabanında zaten kullanılan slug'lar (silinmiş dükkanlarınki dahil).
    /// Neden numara? Aynı adlı iki dükkan aynı adrese sahip olamaz (slug benzersizdir).
    /// </summary>
    public static string Unique(string text, IReadOnlySet<string> taken)
    {
        var baseSlug = BaseFor(text);

        if (!taken.Contains(baseSlug))
        {
            return baseSlug;
        }

        for (var number = 2; ; number++)
        {
            var candidate = $"{baseSlug}-{number}";
            if (!taken.Contains(candidate))
            {
                return candidate;
            }
        }
    }
}
