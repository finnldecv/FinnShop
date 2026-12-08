using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Application.Catalog;

namespace Shop.Api.Tests.Catalog;

[Collection(ApiCollection.Name)]
public class PublicCatalogTests(ApiFixture factory)
{
    private readonly HttpClient _client = factory.CreateApiClient();

    private async Task<PagedResult<ProductDto>> ListAsync(string query)
    {
        var response = await _client.GetAsync($"/api/products?{query}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<PagedResult<ProductDto>>())!;
    }

    [Fact]
    public async Task GetCategories_Always_ReturnsAllSortedByName()
    {
        var prefix = Guid.NewGuid().ToString("N")[..6];
        await factory.SeedCategoryAsync($"{prefix}-b");
        await factory.SeedCategoryAsync($"{prefix}-a");

        var categories = (await _client.GetFromJsonAsync<List<CategoryDto>>("/api/categories"))!;

        categories.Where(c => c.Name.StartsWith(prefix)).Select(c => c.Name).Should().Equal($"{prefix}-a", $"{prefix}-b");
        // The database sorts with its own collation, so only the order of our two names is asserted;
        // an ordinal check of the whole list fails when another test's name differs in case.
    }

    [Fact]
    public async Task GetProducts_Search_MatchesNameAndDescriptionIgnoringCase()
    {
        var category = await factory.SeedCategoryAsync();
        var token = Guid.NewGuid().ToString("N")[..10];
        await factory.SeedProductAsync(category, $"Shirt {token}");
        await factory.SeedProductAsync(category, "Plain", description: $"Made from {token.ToUpperInvariant()} cotton");
        await factory.SeedProductAsync(category, "Unrelated");

        var page = await ListAsync($"search={token}&category={category.Slug}");

        page.TotalCount.Should().Be(2);
        page.Items.Select(p => p.Name).Should().BeEquivalentTo($"Shirt {token}", "Plain");
    }

    [Fact]
    public async Task GetProducts_SearchWithPercentSign_IsTreatedAsLiteral()
    {
        var category = await factory.SeedCategoryAsync();
        await factory.SeedProductAsync(category, "Ordinary");

        var page = await ListAsync($"search=%25&category={category.Slug}");

        page.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task GetProducts_CategoryFilter_ReturnsOnlyThatCategory()
    {
        var shoes = await factory.SeedCategoryAsync();
        var hats = await factory.SeedCategoryAsync();
        await factory.SeedProductAsync(shoes, "Sneaker");
        await factory.SeedProductAsync(hats, "Beanie");

        var page = await ListAsync($"category={hats.Slug}");

        page.Items.Should().ContainSingle().Which.Name.Should().Be("Beanie");
    }

    [Fact]
    public async Task GetProducts_UnknownCategory_ReturnsEmptyPage()
    {
        var page = await ListAsync("category=does-not-exist");

        page.Items.Should().BeEmpty();
        page.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task GetProducts_PriceRange_IsInclusive()
    {
        var category = await factory.SeedCategoryAsync();
        await factory.SeedProductAsync(category, "Cheap", price: 5m);
        await factory.SeedProductAsync(category, "Mid", price: 20m);
        await factory.SeedProductAsync(category, "Pricey", price: 50m);

        var page = await ListAsync($"category={category.Slug}&minPrice=5&maxPrice=20&sort=priceAsc");

        page.Items.Select(p => p.Name).Should().Equal("Cheap", "Mid");
    }

    [Theory]
    [InlineData("priceAsc", "B,C,A")]
    [InlineData("priceDesc", "A,C,B")]
    [InlineData("name", "A,B,C")]
    [InlineData("newest", "C,B,A")]
    public async Task GetProducts_Sort_OrdersResults(string sort, string expected)
    {
        var category = await factory.SeedCategoryAsync();
        var now = DateTimeOffset.UtcNow;
        await factory.SeedProductAsync(category, "A", price: 30m, createdAt: now.AddMinutes(-3));
        await factory.SeedProductAsync(category, "B", price: 10m, createdAt: now.AddMinutes(-2));
        await factory.SeedProductAsync(category, "C", price: 20m, createdAt: now.AddMinutes(-1));

        var page = await ListAsync($"category={category.Slug}&sort={sort}");

        page.Items.Select(p => p.Name).Should().Equal(expected.Split(','));
    }

    [Fact]
    public async Task GetProducts_NoSort_DefaultsToNewestFirst()
    {
        var category = await factory.SeedCategoryAsync();
        var now = DateTimeOffset.UtcNow;
        await factory.SeedProductAsync(category, "Old", createdAt: now.AddMinutes(-2));
        await factory.SeedProductAsync(category, "New", createdAt: now.AddMinutes(-1));

        var page = await ListAsync($"category={category.Slug}");

        page.Items.Select(p => p.Name).Should().Equal("New", "Old");
    }

    [Fact]
    public async Task GetProducts_Paging_ReturnsRequestedSliceAndTotal()
    {
        var category = await factory.SeedCategoryAsync();
        for (var i = 1; i <= 5; i++)
        {
            await factory.SeedProductAsync(category, $"P{i}", price: i);
        }

        var page = await ListAsync($"category={category.Slug}&sort=priceAsc&page=2&pageSize=2");

        page.Items.Select(p => p.Name).Should().Equal("P3", "P4");
        page.Page.Should().Be(2);
        page.PageSize.Should().Be(2);
        page.TotalCount.Should().Be(5);
    }

    [Fact]
    public async Task GetProducts_NoPaging_DefaultsToTwelvePerPage()
    {
        var category = await factory.SeedCategoryAsync();
        for (var i = 0; i < 13; i++)
        {
            await factory.SeedProductAsync(category, $"Item {i}");
        }

        var page = await ListAsync($"category={category.Slug}");

        page.Items.Should().HaveCount(12);
        page.PageSize.Should().Be(12);
        page.TotalCount.Should().Be(13);
    }

    [Fact]
    public async Task GetProducts_HugePageSize_IsCappedAtFifty()
    {
        var page = await ListAsync("pageSize=500");

        page.PageSize.Should().Be(50);
    }

    [Theory]
    [InlineData("sort=bogus")]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("minPrice=-1")]
    [InlineData("minPrice=10&maxPrice=5")]
    public async Task GetProducts_InvalidQuery_ReturnsBadRequest(string query)
    {
        var response = await _client.GetAsync($"/api/products?{query}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetProducts_InactiveProduct_IsHidden()
    {
        var category = await factory.SeedCategoryAsync();
        await factory.SeedProductAsync(category, "Visible");
        await factory.SeedProductAsync(category, "Hidden", isActive: false);

        var page = await ListAsync($"category={category.Slug}");

        page.Items.Select(p => p.Name).Should().Equal("Visible");
    }

    [Fact]
    public async Task GetProductBySlug_ActiveProduct_ReturnsProductWithCategory()
    {
        var category = await factory.SeedCategoryAsync();
        var product = await factory.SeedProductAsync(category, "Findable", price: 12.5m);

        var response = await _client.GetAsync($"/api/products/{product.Slug}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await response.Content.ReadFromJsonAsync<ProductDto>();
        dto!.Name.Should().Be("Findable");
        dto.Price.Should().Be(12.5m);
        dto.CategorySlug.Should().Be(category.Slug);
        dto.ImageUrl.Should().BeNull();
    }

    [Fact]
    public async Task GetProductBySlug_InactiveOrMissing_ReturnsNotFound()
    {
        var category = await factory.SeedCategoryAsync();
        var hidden = await factory.SeedProductAsync(category, "Gone", isActive: false);

        (await _client.GetAsync($"/api/products/{hidden.Slug}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _client.GetAsync("/api/products/no-such-product")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
