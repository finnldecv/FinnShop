using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Application.Carts;
using Shop.Domain.Entities;

namespace Shop.Api.Tests.Carts;

[Collection(ApiCollection.Name)]
public class CartTests(ApiFixture factory)
{
    private async Task<Product> NewProductAsync(decimal price = 10m, int stock = 5, bool active = true) =>
        await factory.SeedProductAsync(await factory.SeedCategoryAsync(), "Cart Item", price, isActive: active, stock: stock);

    private static async Task<CartDto> ReadAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<CartDto>())!;
    }

    private static Task<HttpResponseMessage> AddAsync(HttpClient client, Guid productId, int quantity) =>
        client.PostAsJsonAsync("/api/cart/items", new CartLineRequest(productId, quantity));

    // --- access ---

    [Theory]
    [InlineData("GET", "/api/cart")]
    [InlineData("POST", "/api/cart/items")]
    [InlineData("PUT", "/api/cart/items/00000000-0000-0000-0000-000000000001")]
    [InlineData("DELETE", "/api/cart/items/00000000-0000-0000-0000-000000000001")]
    [InlineData("DELETE", "/api/cart")]
    [InlineData("POST", "/api/cart/merge")]
    public async Task Cart_endpoints_require_a_token(string method, string path)
    {
        var response = await factory.CreateApiClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // --- basic operations ---

    [Fact]
    public async Task New_user_gets_an_empty_cart()
    {
        var cart = await ReadAsync(await (await factory.CreateCustomerClientAsync()).GetAsync("/api/cart"));
        cart.Items.Should().BeEmpty();
        cart.Subtotal.Should().Be(0);
        cart.ItemCount.Should().Be(0);
    }

    [Fact]
    public async Task Add_update_remove_and_clear_work_with_current_prices()
    {
        var client = await factory.CreateCustomerClientAsync();
        var a = await NewProductAsync(10.50m);
        var b = await NewProductAsync(4m);

        await ReadAsync(await AddAsync(client, a.Id, 2));
        var cart = await ReadAsync(await AddAsync(client, b.Id, 1));
        cart.Items.Should().HaveCount(2);
        cart.Subtotal.Should().Be(25m);
        cart.ItemCount.Should().Be(3);
        cart.Items[0].Should().Match<CartItemDto>(i => i.ProductId == a.Id && i.LineTotal == 21m && i.AvailableStock == 5 && i.IsAvailable);

        cart = await ReadAsync(await client.PutAsJsonAsync($"/api/cart/items/{a.Id}", new SetCartQuantityRequest(1)));
        cart.Subtotal.Should().Be(14.50m);

        cart = await ReadAsync(await client.DeleteAsync($"/api/cart/items/{a.Id}"));
        cart.Items.Should().ContainSingle().Which.ProductId.Should().Be(b.Id);

        cart = await ReadAsync(await client.DeleteAsync("/api/cart"));
        cart.Items.Should().BeEmpty();
        (await ReadAsync(await client.GetAsync("/api/cart"))).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Adding_the_same_product_increases_the_quantity()
    {
        var client = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync();

        await AddAsync(client, product.Id, 2);
        var cart = await ReadAsync(await AddAsync(client, product.Id, 2));

        cart.Items.Should().ContainSingle().Which.Quantity.Should().Be(4);
    }

    [Fact]
    public async Task Price_change_shows_in_the_next_read()
    {
        var client = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync(10m);
        await AddAsync(client, product.Id, 2);

        var admin = await factory.CreateAdminClientAsync();
        var update = new Shop.Application.Catalog.UpdateProductRequest(
            product.Name, product.Description, 12.25m, product.StockQuantity, product.CategoryId, false, null);
        (await admin.PutAsJsonAsync($"/api/admin/products/{product.Id}", update)).EnsureSuccessStatusCode();

        var cart = await ReadAsync(await client.GetAsync("/api/cart"));
        cart.Items[0].UnitPrice.Should().Be(12.25m);
        cart.Subtotal.Should().Be(24.50m);
    }

    // --- rejection ---

    [Fact]
    public async Task Quantity_above_stock_is_rejected_on_add_and_update()
    {
        var client = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync(stock: 3);

        (await AddAsync(client, product.Id, 4)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await AddAsync(client, product.Id, 2);
        (await AddAsync(client, product.Id, 2)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await client.PutAsJsonAsync($"/api/cart/items/{product.Id}", new SetCartQuantityRequest(4)))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var cart = await ReadAsync(await client.GetAsync("/api/cart"));
        cart.Items.Should().ContainSingle().Which.Quantity.Should().Be(2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100)]
    public async Task Quantity_outside_1_to_99_is_rejected(int quantity)
    {
        var client = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync(stock: 500);

        (await AddAsync(client, product.Id, quantity)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await AddAsync(client, product.Id, 1);
        (await client.PutAsJsonAsync($"/api/cart/items/{product.Id}", new SetCartQuantityRequest(quantity)))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Adding_an_unknown_inactive_or_out_of_stock_product_is_rejected()
    {
        var client = await factory.CreateCustomerClientAsync();
        var inactive = await NewProductAsync(active: false);
        var empty = await NewProductAsync(stock: 0);

        (await AddAsync(client, Guid.NewGuid(), 1)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await AddAsync(client, inactive.Id, 1)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await AddAsync(client, empty.Id, 1)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Updating_or_removing_a_line_that_is_not_in_the_cart_returns_404()
    {
        var client = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync();

        (await client.PutAsJsonAsync($"/api/cart/items/{product.Id}", new SetCartQuantityRequest(1)))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await client.DeleteAsync($"/api/cart/items/{product.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Client_supplied_price_is_ignored()
    {
        var client = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync(10m);

        var response = await client.PostAsJsonAsync("/api/cart/items", new { productId = product.Id, quantity = 1, price = 0.01m, unitPrice = 0.01m });

        (await ReadAsync(response)).Subtotal.Should().Be(10m);
    }

    // --- availability ---

    [Fact]
    public async Task Inactive_and_out_of_stock_lines_stay_but_are_flagged_and_excluded_from_totals()
    {
        var client = await factory.CreateCustomerClientAsync();
        var kept = await NewProductAsync(10m);
        var gone = await NewProductAsync(20m);
        var sold = await NewProductAsync(30m);
        await AddAsync(client, kept.Id, 1);
        await AddAsync(client, gone.Id, 1);
        await AddAsync(client, sold.Id, 1);

        await factory.UpdateProductAsync(gone.Id, p => p.IsActive = false);
        await factory.UpdateProductAsync(sold.Id, p => p.StockQuantity = 0);

        var cart = await ReadAsync(await client.GetAsync("/api/cart"));
        cart.Items.Should().HaveCount(3);
        cart.Items.Where(i => !i.IsAvailable).Select(i => i.ProductId).Should().BeEquivalentTo([gone.Id, sold.Id]);
        cart.Subtotal.Should().Be(10m);
        cart.ItemCount.Should().Be(1);
    }

    [Fact]
    public async Task Quantity_is_shown_capped_at_stock_after_stock_drops()
    {
        var client = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync(10m, stock: 5);
        await AddAsync(client, product.Id, 4);
        await factory.UpdateProductAsync(product.Id, p => p.StockQuantity = 2);

        var cart = await ReadAsync(await client.GetAsync("/api/cart"));

        cart.Items.Should().ContainSingle().Which.Should().Match<CartItemDto>(i => i.Quantity == 2 && i.LineTotal == 20m && i.IsAvailable);
        cart.Subtotal.Should().Be(20m);
    }

    // --- ownership ---

    [Fact]
    public async Task One_user_cannot_see_or_change_another_users_cart()
    {
        var alice = await factory.CreateCustomerClientAsync();
        var bob = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync();
        await AddAsync(alice, product.Id, 2);

        (await ReadAsync(await bob.GetAsync("/api/cart"))).Items.Should().BeEmpty();
        (await bob.PutAsJsonAsync($"/api/cart/items/{product.Id}", new SetCartQuantityRequest(5)))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await bob.DeleteAsync($"/api/cart/items/{product.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        await bob.DeleteAsync("/api/cart");

        (await ReadAsync(await alice.GetAsync("/api/cart"))).Items.Should().ContainSingle().Which.Quantity.Should().Be(2);
    }

    // --- merge ---

    [Fact]
    public async Task Merge_adds_to_the_cart_and_caps_at_stock_instead_of_failing()
    {
        var client = await factory.CreateCustomerClientAsync();
        var existing = await NewProductAsync(stock: 5);
        var limited = await NewProductAsync(stock: 3);
        var fresh = await NewProductAsync(stock: 10);
        await AddAsync(client, existing.Id, 2);

        var response = await client.PostAsJsonAsync("/api/cart/merge", new[]
        {
            new CartLineRequest(existing.Id, 2),
            new CartLineRequest(limited.Id, 9),
            new CartLineRequest(fresh.Id, 1),
            new CartLineRequest(fresh.Id, 2),
        });

        var cart = await ReadAsync(response);
        cart.Items.Should().HaveCount(3);
        cart.Items.Single(i => i.ProductId == existing.Id).Quantity.Should().Be(4);
        cart.Items.Single(i => i.ProductId == limited.Id).Quantity.Should().Be(3);
        cart.Items.Single(i => i.ProductId == fresh.Id).Quantity.Should().Be(3);
        (await ReadAsync(await client.GetAsync("/api/cart"))).Items.Should().HaveCount(3);
    }

    [Fact]
    public async Task Merge_skips_unknown_inactive_and_out_of_stock_products()
    {
        var client = await factory.CreateCustomerClientAsync();
        var inactive = await NewProductAsync(active: false);
        var empty = await NewProductAsync(stock: 0);
        var good = await NewProductAsync();

        var response = await client.PostAsJsonAsync("/api/cart/merge", new[]
        {
            new CartLineRequest(Guid.NewGuid(), 1),
            new CartLineRequest(inactive.Id, 1),
            new CartLineRequest(empty.Id, 1),
            new CartLineRequest(good.Id, 1),
        });

        (await ReadAsync(response)).Items.Should().ContainSingle().Which.ProductId.Should().Be(good.Id);
    }

    [Fact]
    public async Task Merge_rejects_invalid_quantities()
    {
        var client = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync();

        var response = await client.PostAsJsonAsync("/api/cart/merge", new[] { new CartLineRequest(product.Id, 0) });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // --- preview ---

    [Fact]
    public async Task Preview_works_anonymously_prices_from_the_server_and_saves_nothing()
    {
        var product = await NewProductAsync(7.5m);
        var empty = await NewProductAsync(stock: 0);

        var response = await factory.CreateApiClient().PostAsJsonAsync("/api/cart/preview", new[]
        {
            new CartLineRequest(product.Id, 2),
            new CartLineRequest(empty.Id, 1),
        });

        var cart = await ReadAsync(response);
        cart.Items.Should().HaveCount(2);
        cart.Subtotal.Should().Be(15m);
        cart.ItemCount.Should().Be(2);
        cart.Items.Single(i => i.ProductId == empty.Id).IsAvailable.Should().BeFalse();

        var customer = await factory.CreateCustomerClientAsync();
        (await ReadAsync(await customer.GetAsync("/api/cart"))).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Preview_rejects_unknown_product_ids_and_invalid_quantities()
    {
        var client = factory.CreateApiClient();
        var product = await NewProductAsync();

        (await client.PostAsJsonAsync("/api/cart/preview", new[] { new CartLineRequest(Guid.NewGuid(), 1) }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await client.PostAsJsonAsync("/api/cart/preview", new[] { new CartLineRequest(product.Id, 100) }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await client.PostAsJsonAsync("/api/cart/preview", new[] { new CartLineRequest(Guid.Empty, 1) }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Preview_of_an_empty_list_returns_an_empty_cart()
    {
        var cart = await ReadAsync(await factory.CreateApiClient().PostAsJsonAsync("/api/cart/preview", Array.Empty<CartLineRequest>()));
        cart.Items.Should().BeEmpty();
    }
}
