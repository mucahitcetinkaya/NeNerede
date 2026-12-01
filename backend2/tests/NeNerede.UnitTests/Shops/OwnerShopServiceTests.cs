using NeNerede.Application.Common;
using NeNerede.Application.Shops.Management;

namespace NeNerede.UnitTests.Shops;

public class OwnerShopServiceTests : IDisposable
{
    private readonly ShopHarness _h = new();

    public void Dispose() => _h.Dispose();

    // --- creating ---------------------------------------------------------------------------------

    [Fact]
    public async Task Create_makes_a_draft_with_a_slug_and_the_district_city()
    {
        var shop = await _h.CreateAsync(name: "Ümraniye Berberi");

        Assert.Equal("umraniye-berberi", shop.Slug);
        Assert.Equal("Draft", shop.Status);
        Assert.Equal("Berber", shop.CategoryName);
        Assert.Equal("Ümraniye", shop.DistrictName);
        Assert.NotEqual(0, shop.CityId);
    }

    [Fact]
    public async Task Same_name_gets_a_numbered_slug()
    {
        var first = await _h.CreateAsync(ShopHarness.OwnerA, "Ali Berber");
        var second = await _h.CreateAsync(ShopHarness.OwnerB, "Ali Berber");
        var third = await _h.CreateAsync(ShopHarness.OwnerA, "ali  berber!");

        Assert.Equal("ali-berber", first.Slug);
        Assert.Equal("ali-berber-2", second.Slug);
        Assert.Equal("ali-berber-3", third.Slug);
    }

    [Fact]
    public async Task Slug_of_a_deleted_shop_is_not_given_out_again()
    {
        var first = await _h.CreateAsync(name: "Ali Berber");
        await _h.Owner.DeleteAsync(ShopHarness.OwnerA, first.Id);

        var second = await _h.CreateAsync(name: "Ali Berber");

        Assert.Equal("ali-berber-2", second.Slug);
    }

    [Fact]
    public async Task Inactive_or_unknown_category_is_rejected()
    {
        var inactive = await _h.Owner.CreateAsync(
            ShopHarness.OwnerA, _h.Details() with { CategoryId = _h.InactiveCategoryId });
        var unknown = await _h.Owner.CreateAsync(ShopHarness.OwnerA, _h.Details() with { CategoryId = 9999 });

        Assert.Equal("category_invalid", inactive.Error!.Code);
        Assert.Equal("category_invalid", unknown.Error!.Code);
    }

    [Fact]
    public async Task Unknown_district_is_rejected()
    {
        var result = await _h.Owner.CreateAsync(ShopHarness.OwnerA, _h.Details() with { DistrictId = 9999 });

        Assert.Equal("district_invalid", result.Error!.Code);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
    }

    [Fact]
    public async Task Blank_optional_fields_are_stored_as_empty()
    {
        var result = await _h.Owner.CreateAsync(
            ShopHarness.OwnerA, _h.Details(phone: "  ", whatsApp: "") with { Address = "   " });

        Assert.Null(result.Value.Phone);
        Assert.Null(result.Value.WhatsAppNumber);
        Assert.Null(result.Value.Address);
    }

    // --- ownership --------------------------------------------------------------------------------

    [Fact]
    public async Task Owner_sees_only_their_own_shops()
    {
        await _h.CreateAsync(ShopHarness.OwnerA, "A Berber");
        await _h.CreateAsync(ShopHarness.OwnerB, "B Berber");

        var listA = await _h.Owner.ListAsync(ShopHarness.OwnerA);

        Assert.Equal(["A Berber"], listA.Select(s => s.Name));
    }

    [Fact]
    public async Task Another_owners_shop_is_reported_as_not_found_for_every_action()
    {
        var shop = await _h.CreateAsync(ShopHarness.OwnerA);
        const string intruder = ShopHarness.OwnerB;

        var results = new[]
        {
            (await _h.Owner.GetAsync(intruder, shop.Id)).Error,
            (await _h.Owner.UpdateAsync(intruder, shop.Id, _h.Details("Hacked"))).Error,
            (await _h.Owner.SetWorkingHoursAsync(intruder, shop.Id, ShopHarness.Week())).Error,
            (await _h.Owner.PublishAsync(intruder, shop.Id)).Error,
            (await _h.Owner.UnpublishAsync(intruder, shop.Id)).Error,
            await _h.Owner.DeleteAsync(intruder, shop.Id)
        };

        Assert.All(results, error =>
        {
            Assert.NotNull(error);
            Assert.Equal("shop_not_found", error.Code);
            Assert.Equal(ErrorKind.NotFound, error.Kind);
        });

        // Nothing changed for the real owner.
        var still = (await _h.Owner.GetAsync(ShopHarness.OwnerA, shop.Id)).Value;
        Assert.Equal("Ali Berber", still.Name);
    }

    [Fact]
    public async Task Unknown_shop_id_gives_the_same_answer_as_someone_elses_shop()
    {
        var result = await _h.Owner.GetAsync(ShopHarness.OwnerA, 424242);

        Assert.Equal("shop_not_found", result.Error!.Code);
    }

    // --- updating ---------------------------------------------------------------------------------

    [Fact]
    public async Task Update_changes_the_details_but_keeps_the_slug()
    {
        var shop = await _h.CreateAsync(name: "Ali Berber");

        var updated = await _h.Owner.UpdateAsync(
            ShopHarness.OwnerA, shop.Id, _h.Details("Yeni Ad", districtId: _h.OtherDistrictId));

        Assert.Equal("Yeni Ad", updated.Value.Name);
        Assert.Equal("Kadıköy", updated.Value.DistrictName);
        Assert.Equal("ali-berber", updated.Value.Slug);
    }

    // --- publishing -------------------------------------------------------------------------------

    [Fact]
    public async Task Published_shop_shows_in_the_public_list_and_page_and_hidden_again_after_unpublish()
    {
        var shop = await _h.CreateAsync(name: "Ali Berber");
        Assert.Null(await _h.Public.GetBySlugAsync("ali-berber"));

        var published = await _h.Owner.PublishAsync(ShopHarness.OwnerA, shop.Id);
        var list = await _h.Public.ListByDistrictAsync(_h.DistrictId, null, 1, 20);
        var page = await _h.Public.GetBySlugAsync("ali-berber");

        Assert.Equal("Published", published.Value.Status);
        Assert.Equal(1, list.Total);
        Assert.Equal("Ali Berber", page!.Name);
        Assert.Equal("Test İl", page.CityName);

        await _h.Owner.UnpublishAsync(ShopHarness.OwnerA, shop.Id);

        Assert.Equal(0, (await _h.Public.ListByDistrictAsync(_h.DistrictId, null, 1, 20)).Total);
        Assert.Null(await _h.Public.GetBySlugAsync("ali-berber"));
    }

    [Fact]
    public async Task Publishing_needs_a_phone_or_a_whatsapp_number()
    {
        var noContact = await _h.Owner.CreateAsync(ShopHarness.OwnerA, _h.Details(phone: null));
        var onlyWhatsApp = await _h.Owner.CreateAsync(
            ShopHarness.OwnerA, _h.Details("Mehmet Berber", phone: null, whatsApp: "05321234567"));

        var refused = await _h.Owner.PublishAsync(ShopHarness.OwnerA, noContact.Value.Id);
        var accepted = await _h.Owner.PublishAsync(ShopHarness.OwnerA, onlyWhatsApp.Value.Id);

        Assert.Equal("shop_incomplete", refused.Error!.Code);
        Assert.True(accepted.IsSuccess);
    }

    [Fact]
    public async Task Publishing_and_unpublishing_twice_is_harmless()
    {
        var shop = await _h.CreateAsync();

        await _h.Owner.PublishAsync(ShopHarness.OwnerA, shop.Id);
        var again = await _h.Owner.PublishAsync(ShopHarness.OwnerA, shop.Id);
        await _h.Owner.UnpublishAsync(ShopHarness.OwnerA, shop.Id);
        var unpublishedAgain = await _h.Owner.UnpublishAsync(ShopHarness.OwnerA, shop.Id);

        Assert.Equal("Published", again.Value.Status);
        Assert.Equal("Draft", unpublishedAgain.Value.Status);
    }

    // --- deleting ---------------------------------------------------------------------------------

    [Fact]
    public async Task Deleted_shop_disappears_for_the_owner_and_the_public()
    {
        var shop = await _h.CreateAsync();
        await _h.Owner.PublishAsync(ShopHarness.OwnerA, shop.Id);

        var error = await _h.Owner.DeleteAsync(ShopHarness.OwnerA, shop.Id);

        Assert.Null(error);
        Assert.Empty(await _h.Owner.ListAsync(ShopHarness.OwnerA));
        Assert.Equal("shop_not_found", (await _h.Owner.GetAsync(ShopHarness.OwnerA, shop.Id)).Error!.Code);
        Assert.Equal(0, (await _h.Public.ListByDistrictAsync(_h.DistrictId, null, 1, 20)).Total);
    }

    // --- working hours ----------------------------------------------------------------------------

    [Fact]
    public async Task Working_hours_can_be_set_and_replaced()
    {
        var shop = await _h.CreateAsync();

        var first = await _h.Owner.SetWorkingHoursAsync(ShopHarness.OwnerA, shop.Id, ShopHarness.Week());
        var second = await _h.Owner.SetWorkingHoursAsync(
            ShopHarness.OwnerA, shop.Id, ShopHarness.Week(new TimeOnly(10, 0), new TimeOnly(20, 30)));

        Assert.Equal(7, first.Value.WorkingHours.Count);
        Assert.Equal(7, second.Value.WorkingHours.Count);
        Assert.Equal(DayOfWeek.Monday, second.Value.WorkingHours[0].Day);
        Assert.Equal(DayOfWeek.Sunday, second.Value.WorkingHours[6].Day);
        Assert.Equal(new TimeOnly(10, 0), second.Value.WorkingHours[0].OpensAt);
        Assert.Equal(new TimeOnly(20, 30), second.Value.WorkingHours[0].ClosesAt);
        Assert.True(second.Value.WorkingHours[6].IsClosed);
        Assert.Null(second.Value.WorkingHours[6].OpensAt);
    }

    [Fact]
    public async Task Public_page_shows_the_working_hours()
    {
        var shop = await _h.CreateAsync(name: "Ali Berber");
        await _h.Owner.SetWorkingHoursAsync(ShopHarness.OwnerA, shop.Id, ShopHarness.Week());
        await _h.Owner.PublishAsync(ShopHarness.OwnerA, shop.Id);

        var page = await _h.Public.GetBySlugAsync("ali-berber");

        Assert.Equal(7, page!.WorkingHours.Count);
    }

    [Fact]
    public async Task A_closed_day_ignores_any_times_sent_with_it()
    {
        var shop = await _h.CreateAsync();
        var week = ShopHarness.Week().Days.ToList();
        week[0] = new WorkingHourItem(week[0].Day, true, new TimeOnly(9, 0), new TimeOnly(10, 0));

        var result = await _h.Owner.SetWorkingHoursAsync(
            ShopHarness.OwnerA, shop.Id, new SetWorkingHoursRequest(week));

        var day = result.Value.WorkingHours.Single(w => w.Day == week[0].Day);
        Assert.True(day.IsClosed);
        Assert.Null(day.OpensAt);
        Assert.Null(day.ClosesAt);
    }

    [Fact]
    public async Task Working_hours_must_describe_each_weekday_exactly_once()
    {
        var shop = await _h.CreateAsync();
        var sixDays = new SetWorkingHoursRequest(ShopHarness.Week().Days.Take(6).ToList());
        var duplicate = ShopHarness.Week().Days.Take(6).Append(ShopHarness.Week().Days[0]).ToList();

        var few = await _h.Owner.SetWorkingHoursAsync(ShopHarness.OwnerA, shop.Id, sixDays);
        var twice = await _h.Owner.SetWorkingHoursAsync(
            ShopHarness.OwnerA, shop.Id, new SetWorkingHoursRequest(duplicate));

        Assert.Equal("working_hours_invalid", few.Error!.Code);
        Assert.Equal("working_hours_invalid", twice.Error!.Code);
    }

    [Fact]
    public async Task An_open_day_needs_times_and_closing_must_be_after_opening()
    {
        var shop = await _h.CreateAsync();
        var noTimes = ShopHarness.Week().Days.ToList();
        noTimes[1] = noTimes[1] with { OpensAt = null };
        var backwards = ShopHarness.Week(new TimeOnly(18, 0), new TimeOnly(9, 0));

        var missing = await _h.Owner.SetWorkingHoursAsync(
            ShopHarness.OwnerA, shop.Id, new SetWorkingHoursRequest(noTimes));
        var reversed = await _h.Owner.SetWorkingHoursAsync(ShopHarness.OwnerA, shop.Id, backwards);

        Assert.Equal("working_hours_invalid", missing.Error!.Code);
        Assert.Equal("working_hours_invalid", reversed.Error!.Code);
    }

    [Fact]
    public async Task Rejected_working_hours_leave_the_old_ones_in_place()
    {
        var shop = await _h.CreateAsync();
        await _h.Owner.SetWorkingHoursAsync(ShopHarness.OwnerA, shop.Id, ShopHarness.Week());

        await _h.Owner.SetWorkingHoursAsync(
            ShopHarness.OwnerA, shop.Id, ShopHarness.Week(new TimeOnly(18, 0), new TimeOnly(9, 0)));

        var current = (await _h.Owner.GetAsync(ShopHarness.OwnerA, shop.Id)).Value;
        Assert.Equal(new TimeOnly(9, 0), current.WorkingHours[0].OpensAt);
    }
}
