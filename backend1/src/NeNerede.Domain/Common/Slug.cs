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
}
