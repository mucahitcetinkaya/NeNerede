using NeNerede.Domain.Common;

namespace NeNerede.UnitTests;

public class SlugTests
{
    [Theory]
    [InlineData("Ümraniye Berberi", "umraniye-berberi")]
    [InlineData("ISPARTA Çay Evi", "isparta-cay-evi")]
    [InlineData("  Şişli   Kuaför!  ", "sisli-kuafor")]
    [InlineData("İnegöl Köftecisi", "inegol-koftecisi")]
    public void From_converts_turkish_text_to_url_friendly_slug(string input, string expected)
    {
        Assert.Equal(expected, Slug.From(input));
    }

    [Fact]
    public void From_rejects_empty_text()
    {
        Assert.Throws<ArgumentException>(() => Slug.From("  "));
    }
}
