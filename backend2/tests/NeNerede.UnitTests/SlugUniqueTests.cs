using NeNerede.Domain.Common;

namespace NeNerede.UnitTests;

public class SlugUniqueTests
{
    [Fact]
    public void Free_slug_is_returned_as_is()
    {
        Assert.Equal("ali-berber", Slug.Unique("Ali Berber", new HashSet<string>()));
    }

    [Fact]
    public void Taken_slug_gets_the_first_free_number()
    {
        var taken = new HashSet<string> { "ali-berber", "ali-berber-2", "ali-berber-4" };

        Assert.Equal("ali-berber-3", Slug.Unique("Ali Berber", taken));
    }

    [Fact]
    public void Name_without_latin_letters_falls_back_to_dukkan()
    {
        Assert.Equal("dukkan", Slug.Unique("!!!", new HashSet<string>()));
        Assert.Equal("dukkan-2", Slug.Unique("???", new HashSet<string> { "dukkan" }));
    }

    [Fact]
    public void Very_long_names_are_cut_to_leave_room_for_the_number()
    {
        var slug = Slug.Unique(new string('a', 500), new HashSet<string>());

        Assert.Equal(200, slug.Length);
    }
}
