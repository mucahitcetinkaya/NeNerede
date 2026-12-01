using Ardalis.Specification;
using NSubstitute;
using NeNerede.Application.Abstractions;
using NeNerede.Application.Shops;
using NeNerede.Domain.Shops;

namespace NeNerede.UnitTests;

/// <summary>
/// Here the repository is a mock (a fake object), so the service is tested without any database.
/// </summary>
public class ShopServiceTests
{
    private readonly IReadRepository<Shop> _repository = Substitute.For<IReadRepository<Shop>>();
    private readonly ShopService _service;

    public ShopServiceTests()
    {
        _service = new ShopService(_repository);
    }

    private void GivenRepositoryReturns(int total, params ShopSummaryResponse[] items)
    {
        _repository.CountAsync(Arg.Any<ISpecification<Shop>>(), Arg.Any<CancellationToken>()).Returns(total);
        _repository.ListAsync(Arg.Any<ISpecification<Shop, ShopSummaryResponse>>(), Arg.Any<CancellationToken>())
            .Returns(items.ToList());
    }

    [Fact]
    public async Task Returns_items_and_total_from_the_repository()
    {
        var shop = new ShopSummaryResponse(1, "Ali Berber", "ali-berber", null, null, null, "Berber", "Ümraniye");
        GivenRepositoryReturns(total: 7, shop);

        var result = await _service.ListByDistrictAsync(districtId: 1, categoryId: null, page: 1, pageSize: 20);

        Assert.Equal(7, result.Total);
        Assert.Equal([shop], result.Items);
    }

    [Theory]
    [InlineData(0, 0, 1, ShopService.DefaultPageSize)]
    [InlineData(-3, 500, 1, ShopService.MaxPageSize)]
    [InlineData(4, 10, 4, 10)]
    public async Task Normalizes_page_and_page_size(int page, int pageSize, int expectedPage, int expectedSize)
    {
        GivenRepositoryReturns(total: 0);

        var result = await _service.ListByDistrictAsync(1, null, page, pageSize);

        Assert.Equal(expectedPage, result.Page);
        Assert.Equal(expectedSize, result.PageSize);
    }
}
