using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shop.Application.Carts;
using Shop.Application.Catalog;
using Shop.Application.Orders;
using Shop.Domain.Entities;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.Tests.Orders;

[Collection(ApiCollection.Name)]
public class OrderTests(ApiFixture factory)
{
    private static readonly ShippingAddressRequest Address =
        new("Ada Lovelace", "1 Main St", null, "London", "N1 1AA", "gb");

    private async Task<Product> NewProductAsync(decimal price = 10m, int stock = 5, bool active = true) =>
        await factory.SeedProductAsync(await factory.SeedCategoryAsync(), "Order Item", price, isActive: active, stock: stock);

    private static async Task AddToCartAsync(HttpClient client, Product product, int quantity)
    {
        var response = await client.PostAsJsonAsync("/api/cart/items", new CartLineRequest(product.Id, quantity));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static Task<HttpResponseMessage> CheckoutAsync(
        HttpClient client, string? key = null, string token = "tok_success", ShippingAddressRequest? address = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
        {
            Content = JsonContent.Create(new CreateOrderRequest(address ?? Address, token)),
        };
        request.Headers.Add("Idempotency-Key", key ?? Guid.NewGuid().ToString());
        return client.SendAsync(request);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode status = HttpStatusCode.OK)
    {
        response.StatusCode.Should().Be(status);
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.Should().Be(status);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("code").GetString().Should().Be(code);
        return problem;
    }

    private async Task<int> StockAsync(Guid productId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Products
            .Where(p => p.Id == productId).Select(p => p.StockQuantity).SingleAsync();
    }

    private async Task<int> OrderCountAsync(Guid productId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().OrderItems.CountAsync(i => i.ProductId == productId);
    }

    private static async Task<CartDto> CartAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<CartDto>("/api/cart"))!;

    private static StringContent Json(string json) => new(json, System.Text.Encoding.UTF8, "application/json");

    // --- access ---

    [Theory]
    [InlineData("POST", "/api/orders")]
    [InlineData("GET", "/api/orders")]
    [InlineData("GET", "/api/orders/00000000-0000-0000-0000-000000000001")]
    [InlineData("GET", "/api/admin/orders")]
    [InlineData("GET", "/api/admin/orders/00000000-0000-0000-0000-000000000001")]
    [InlineData("PUT", "/api/admin/orders/00000000-0000-0000-0000-000000000001/status")]
    public async Task Order_endpoints_require_a_token(string method, string path)
    {
        var response = await factory.CreateApiClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("GET", "/api/admin/orders")]
    [InlineData("GET", "/api/admin/orders/00000000-0000-0000-0000-000000000001")]
    [InlineData("PUT", "/api/admin/orders/00000000-0000-0000-0000-000000000001/status")]
    public async Task Admin_order_endpoints_reject_customers(string method, string path)
    {
        var client = await factory.CreateCustomerClientAsync();
        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // --- creating an order ---

    [Fact]
    public async Task Checkout_creates_a_paid_order_with_snapshots_decrements_stock_and_clears_the_cart()
    {
        var client = await factory.CreateCustomerClientAsync();
        var a = await NewProductAsync(10.50m, stock: 5);
        var b = await NewProductAsync(4m, stock: 3);
        await AddToCartAsync(client, a, 2);
        await AddToCartAsync(client, b, 1);

        var response = await CheckoutAsync(client);
        response.Headers.Location.Should().NotBeNull();
        var order = await ReadAsync<OrderDto>(response, HttpStatusCode.Created);

        order.Status.Should().Be("Paid");
        order.Subtotal.Should().Be(25m);
        order.Total.Should().Be(25m);
        order.ShippingAddress.Country.Should().Be("GB");
        order.Items.Should().HaveCount(2);
        order.Items.Single(i => i.ProductId == a.Id).Should().Match<OrderItemDto>(i =>
            i.UnitPrice == 10.50m && i.Quantity == 2 && i.LineTotal == 21m && i.ProductName == "Order Item");

        (await StockAsync(a.Id)).Should().Be(3);
        (await StockAsync(b.Id)).Should().Be(2);
        (await CartAsync(client)).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task A_later_price_change_does_not_alter_an_existing_order()
    {
        var client = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync(10m);
        await AddToCartAsync(client, product, 2);
        var order = await ReadAsync<OrderDto>(await CheckoutAsync(client), HttpStatusCode.Created);

        await factory.UpdateProductAsync(product.Id, p => { p.Price = 99m; p.Name = "Renamed"; });

        var fetched = await ReadAsync<OrderDto>(await client.GetAsync($"/api/orders/{order.Id}"));
        fetched.Total.Should().Be(20m);
        fetched.Items.Single().Should().Match<OrderItemDto>(i =>
            i.UnitPrice == 10m && i.LineTotal == 20m && i.ProductName == "Order Item");
    }

    [Fact]
    public async Task Failed_payment_returns_payment_failed_and_changes_nothing()
    {
        var client = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync(stock: 5);
        await AddToCartAsync(client, product, 2);

        await ReadProblemAsync(await CheckoutAsync(client, token: "tok_fail"), HttpStatusCode.PaymentRequired, "payment_failed");

        (await StockAsync(product.Id)).Should().Be(5);
        (await CartAsync(client)).Items.Should().ContainSingle().Which.Quantity.Should().Be(2);
        (await OrderCountAsync(product.Id)).Should().Be(0);
        (await ReadAsync<PagedResult<OrderDto>>(await client.GetAsync("/api/orders"))).TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Unknown_payment_token_fails_the_payment()
    {
        var client = await factory.CreateCustomerClientAsync();
        await AddToCartAsync(client, await NewProductAsync(), 1);
        await ReadProblemAsync(await CheckoutAsync(client, token: "tok_other"), HttpStatusCode.PaymentRequired, "payment_failed");
    }

    [Fact]
    public async Task Repeating_the_idempotency_key_returns_the_same_order_without_a_second_charge()
    {
        var client = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync(stock: 5);
        await AddToCartAsync(client, product, 2);

        var first = await ReadAsync<OrderDto>(await CheckoutAsync(client, "key-1"), HttpStatusCode.Created);
        var second = await ReadAsync<OrderDto>(await CheckoutAsync(client, "key-1"));

        second.Id.Should().Be(first.Id);
        (await StockAsync(product.Id)).Should().Be(3);
        (await ReadAsync<PagedResult<OrderDto>>(await client.GetAsync("/api/orders"))).TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task Simultaneous_requests_with_the_same_key_create_one_order()
    {
        var client = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync(stock: 5);
        await AddToCartAsync(client, product, 1);

        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => CheckoutAsync(client, "same-key")));

        var orders = new List<OrderDto>();
        foreach (var response in responses)
        {
            response.StatusCode.Should().BeOneOf(HttpStatusCode.Created, HttpStatusCode.OK);
            orders.Add((await response.Content.ReadFromJsonAsync<OrderDto>())!);
        }

        orders.Select(o => o.Id).Distinct().Should().HaveCount(1);
        (await StockAsync(product.Id)).Should().Be(4);
    }

    [Fact]
    public async Task The_same_key_from_another_user_is_a_separate_order()
    {
        var product = await NewProductAsync(stock: 5);
        var one = await factory.CreateCustomerClientAsync();
        var two = await factory.CreateCustomerClientAsync();
        await AddToCartAsync(one, product, 1);
        await AddToCartAsync(two, product, 1);

        var a = await ReadAsync<OrderDto>(await CheckoutAsync(one, "shared"), HttpStatusCode.Created);
        var b = await ReadAsync<OrderDto>(await CheckoutAsync(two, "shared"), HttpStatusCode.Created);
        a.Id.Should().NotBe(b.Id);
    }

    [Fact]
    public async Task Missing_or_oversized_idempotency_key_is_rejected()
    {
        var client = await factory.CreateCustomerClientAsync();
        await AddToCartAsync(client, await NewProductAsync(), 1);

        var noKey = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
        {
            Content = JsonContent.Create(new CreateOrderRequest(Address, "tok_success")),
        };
        (await client.SendAsync(noKey)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CheckoutAsync(client, new string('k', 101))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Empty_cart_returns_empty_cart()
    {
        var client = await factory.CreateCustomerClientAsync();
        await ReadProblemAsync(await CheckoutAsync(client), HttpStatusCode.BadRequest, "empty_cart");
    }

    [Fact]
    public async Task Inactive_product_returns_items_unavailable()
    {
        var client = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync();
        await AddToCartAsync(client, product, 1);
        await factory.UpdateProductAsync(product.Id, p => p.IsActive = false);

        await ReadProblemAsync(await CheckoutAsync(client), HttpStatusCode.BadRequest, "items_unavailable");
        (await StockAsync(product.Id)).Should().Be(5);
    }

    [Fact]
    public async Task Insufficient_stock_returns_409_listing_the_products_and_changes_nothing()
    {
        var client = await factory.CreateCustomerClientAsync();
        var ok = await NewProductAsync(stock: 5);
        var shortProduct = await NewProductAsync(stock: 5);
        await AddToCartAsync(client, ok, 2);
        await AddToCartAsync(client, shortProduct, 4);
        await factory.UpdateProductAsync(shortProduct.Id, p => p.StockQuantity = 1);

        var problem = await ReadProblemAsync(await CheckoutAsync(client), HttpStatusCode.Conflict, "insufficient_stock");

        var products = problem.GetProperty("products").EnumerateArray().ToList();
        products.Should().ContainSingle();
        products[0].GetProperty("productId").GetGuid().Should().Be(shortProduct.Id);
        products[0].GetProperty("requested").GetInt32().Should().Be(4);
        products[0].GetProperty("available").GetInt32().Should().Be(1);
        (await StockAsync(ok.Id)).Should().Be(5);
        (await CartAsync(client)).Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task Two_buyers_cannot_both_buy_the_last_unit()
    {
        var product = await NewProductAsync(stock: 1);
        var clients = new List<HttpClient>();
        for (var i = 0; i < 4; i++)
        {
            var client = await factory.CreateCustomerClientAsync();
            await AddToCartAsync(client, product, 1);
            clients.Add(client);
        }

        var responses = await Task.WhenAll(clients.Select(c => CheckoutAsync(c)));

        responses.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(1);
        responses.Count(r => r.StatusCode == HttpStatusCode.Conflict).Should().Be(3);
        (await StockAsync(product.Id)).Should().Be(0);
        (await OrderCountAsync(product.Id)).Should().Be(1);
    }

    [Theory]
    [InlineData("", "1 Main St", "London", "N1", "GB")]
    [InlineData("Ada", "", "London", "N1", "GB")]
    [InlineData("Ada", "1 Main St", "", "N1", "GB")]
    [InlineData("Ada", "1 Main St", "London", "", "GB")]
    [InlineData("Ada", "1 Main St", "London", "N1", "")]
    [InlineData("Ada", "1 Main St", "London", "N1", "GBR")]
    [InlineData("Ada", "1 Main St", "London", "N1", "G1")]
    public async Task Invalid_shipping_address_is_rejected(string name, string line1, string city, string postal, string country)
    {
        var client = await factory.CreateCustomerClientAsync();
        await AddToCartAsync(client, await NewProductAsync(), 1);

        var response = await CheckoutAsync(client, address: new ShippingAddressRequest(name, line1, null, city, postal, country));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CartAsync(client)).Items.Should().HaveCount(1);
    }

    [Fact]
    public async Task Missing_payment_token_is_rejected()
    {
        var client = await factory.CreateCustomerClientAsync();
        await AddToCartAsync(client, await NewProductAsync(), 1);
        (await CheckoutAsync(client, token: "")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // --- reading orders ---

    [Fact]
    public async Task Orders_are_listed_newest_first_and_paged()
    {
        var client = await factory.CreateCustomerClientAsync();
        var ids = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            await AddToCartAsync(client, await NewProductAsync(), 1);
            ids.Add((await ReadAsync<OrderDto>(await CheckoutAsync(client), HttpStatusCode.Created)).Id);
        }

        var page1 = await ReadAsync<PagedResult<OrderDto>>(await client.GetAsync("/api/orders?pageSize=2"));
        page1.TotalCount.Should().Be(3);
        page1.Items.Select(o => o.Id).Should().Equal(ids[2], ids[1]);

        var page2 = await ReadAsync<PagedResult<OrderDto>>(await client.GetAsync("/api/orders?pageSize=2&page=2"));
        page2.Items.Select(o => o.Id).Should().Equal(ids[0]);

        (await client.GetAsync("/api/orders?page=0")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_user_cannot_read_another_users_order()
    {
        var owner = await factory.CreateCustomerClientAsync();
        await AddToCartAsync(owner, await NewProductAsync(), 1);
        var order = await ReadAsync<OrderDto>(await CheckoutAsync(owner), HttpStatusCode.Created);

        var other = await factory.CreateCustomerClientAsync();
        (await other.GetAsync($"/api/orders/{order.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ReadAsync<PagedResult<OrderDto>>(await other.GetAsync("/api/orders"))).TotalCount.Should().Be(0);
        (await owner.GetAsync($"/api/orders/{order.Id}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // --- admin ---

    [Fact]
    public async Task Admin_can_list_filter_and_read_orders_with_the_customer()
    {
        var admin = await factory.CreateAdminClientAsync();
        var client = await factory.CreateCustomerClientAsync();
        await AddToCartAsync(client, await NewProductAsync(), 1);
        var order = await ReadAsync<OrderDto>(await CheckoutAsync(client), HttpStatusCode.Created);

        var detail = await ReadAsync<AdminOrderDto>(await admin.GetAsync($"/api/admin/orders/{order.Id}"));
        detail.Customer.Email.Should().StartWith("customer-");
        detail.Items.Should().HaveCount(1);

        var paid = await ReadAsync<PagedResult<AdminOrderDto>>(await admin.GetAsync("/api/admin/orders?status=Paid&pageSize=50"));
        paid.Items.Should().Contain(o => o.Id == order.Id);
        paid.Items.Should().OnlyContain(o => o.Status == "Paid");

        var delivered = await ReadAsync<PagedResult<AdminOrderDto>>(await admin.GetAsync("/api/admin/orders?status=Delivered&pageSize=50"));
        delivered.Items.Should().NotContain(o => o.Id == order.Id);

        (await admin.GetAsync("/api/admin/orders?status=Nonsense")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await admin.GetAsync($"/api/admin/orders/{Guid.NewGuid()}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task<HttpResponseMessage> SetStatusAsync(HttpClient admin, Guid orderId, string status) =>
        await admin.PutAsync($"/api/admin/orders/{orderId}/status", Json($$"""{"status":"{{status}}"}"""));

    private async Task<(OrderDto Order, Product Product)> PaidOrderAsync(int quantity = 2)
    {
        var client = await factory.CreateCustomerClientAsync();
        var product = await NewProductAsync(stock: 5);
        await AddToCartAsync(client, product, quantity);
        return (await ReadAsync<OrderDto>(await CheckoutAsync(client), HttpStatusCode.Created), product);
    }

    [Fact]
    public async Task Admin_moves_an_order_from_paid_to_shipped_to_delivered()
    {
        var admin = await factory.CreateAdminClientAsync();
        var (order, _) = await PaidOrderAsync();

        (await ReadAsync<AdminOrderDto>(await SetStatusAsync(admin, order.Id, "Shipped"))).Status.Should().Be("Shipped");
        (await ReadAsync<AdminOrderDto>(await SetStatusAsync(admin, order.Id, "Delivered"))).Status.Should().Be("Delivered");
    }

    [Theory]
    [InlineData("Delivered")]
    [InlineData("Paid")]
    [InlineData("Pending")]
    public async Task Invalid_transitions_from_paid_return_409(string target)
    {
        var admin = await factory.CreateAdminClientAsync();
        var (order, _) = await PaidOrderAsync();
        await ReadProblemAsync(await SetStatusAsync(admin, order.Id, target), HttpStatusCode.Conflict, "invalid_status_transition");
    }

    [Fact]
    public async Task Shipped_and_delivered_orders_cannot_be_cancelled_or_moved_back()
    {
        var admin = await factory.CreateAdminClientAsync();
        var (order, product) = await PaidOrderAsync();
        await SetStatusAsync(admin, order.Id, "Shipped");

        await ReadProblemAsync(await SetStatusAsync(admin, order.Id, "Cancelled"), HttpStatusCode.Conflict, "invalid_status_transition");
        await ReadProblemAsync(await SetStatusAsync(admin, order.Id, "Paid"), HttpStatusCode.Conflict, "invalid_status_transition");

        await SetStatusAsync(admin, order.Id, "Delivered");
        await ReadProblemAsync(await SetStatusAsync(admin, order.Id, "Cancelled"), HttpStatusCode.Conflict, "invalid_status_transition");
        (await StockAsync(product.Id)).Should().Be(3);
    }

    [Fact]
    public async Task Cancelling_restores_stock_once()
    {
        var admin = await factory.CreateAdminClientAsync();
        var (order, product) = await PaidOrderAsync(quantity: 2);
        (await StockAsync(product.Id)).Should().Be(3);

        (await ReadAsync<AdminOrderDto>(await SetStatusAsync(admin, order.Id, "Cancelled"))).Status.Should().Be("Cancelled");
        (await StockAsync(product.Id)).Should().Be(5);

        await ReadProblemAsync(await SetStatusAsync(admin, order.Id, "Cancelled"), HttpStatusCode.Conflict, "invalid_status_transition");
        (await StockAsync(product.Id)).Should().Be(5);
    }

    [Fact]
    public async Task Simultaneous_cancellations_restore_stock_only_once()
    {
        var admin = await factory.CreateAdminClientAsync();
        var (order, product) = await PaidOrderAsync(quantity: 2);

        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => SetStatusAsync(admin, order.Id, "Cancelled")));

        responses.Count(r => r.StatusCode == HttpStatusCode.OK).Should().Be(1);
        responses.Count(r => r.StatusCode == HttpStatusCode.Conflict).Should().Be(3);
        (await StockAsync(product.Id)).Should().Be(5);
    }

    [Fact]
    public async Task Status_update_validates_input_and_finds_the_order()
    {
        var admin = await factory.CreateAdminClientAsync();
        var (order, _) = await PaidOrderAsync();

        (await SetStatusAsync(admin, order.Id, "Nonsense")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await SetStatusAsync(admin, Guid.NewGuid(), "Shipped")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
