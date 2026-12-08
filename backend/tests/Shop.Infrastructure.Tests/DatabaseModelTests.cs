using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shop.Domain.Entities;
using Shop.Infrastructure.Identity;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Tests;

public class DatabaseModelTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private static readonly Dictionary<string, string?> AdminSettings = new()
    {
        ["Seed:AdminEmail"] = "admin@example.test",
        ["Seed:AdminPassword"] = "Admin#12345-test",
    };

    [Fact]
    public async Task Seed_RunTwice_CreatesNoDuplicates()
    {
        await using var provider = await postgres.CreateProviderAsync(AdminSettings);

        for (var i = 0; i < 2; i++)
        {
            await using var scope = provider.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DbSeeder>().SeedAsync();
        }

        await using var check = provider.CreateAsyncScope();
        var db = check.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Categories.CountAsync()).Should().Be(5);
        (await db.Products.CountAsync()).Should().Be(20);
        (await db.Roles.Select(r => r.Name).ToListAsync()).Should().BeEquivalentTo("Admin", "Customer");
        (await db.Users.CountAsync()).Should().Be(1);

        var users = check.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await users.FindByEmailAsync("admin@example.test");
        (await users.IsInRoleAsync(admin!, "Admin")).Should().BeTrue();
    }

    [Fact]
    public async Task Seed_WithoutAdminSettings_SkipsAdminUser()
    {
        await using var provider = await postgres.CreateProviderAsync();
        await using var scope = provider.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<DbSeeder>().SeedAsync();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Users.CountAsync()).Should().Be(0);
        (await db.Products.CountAsync()).Should().Be(20);
    }

    [Fact]
    public async Task Save_DuplicateCategorySlug_Throws()
    {
        await using var db = await NewContextAsync();
        db.Categories.AddRange(
            new Category { Name = "A", Slug = "same" },
            new Category { Name = "B", Slug = "same" });

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Save_DuplicateProductSlug_Throws()
    {
        await using var db = await NewContextAsync();
        var category = new Category { Name = "A", Slug = "a" };
        db.Categories.Add(category);
        db.Products.AddRange(NewProduct(category, "same"), NewProduct(category, "same"));

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Save_SecondCartForSameUser_Throws()
    {
        await using var db = await NewContextAsync();
        var user = await AddUserAsync(db);
        db.Carts.AddRange(new Cart { UserId = user.Id }, new Cart { UserId = user.Id });

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Save_SameProductTwiceInCart_Throws()
    {
        await using var db = await NewContextAsync();
        var user = await AddUserAsync(db);
        var category = new Category { Name = "A", Slug = "a" };
        var product = NewProduct(category, "p");
        db.Products.Add(product);
        db.Carts.Add(new Cart
        {
            UserId = user.Id,
            Items =
            [
                new CartItem { ProductId = product.Id, Quantity = 1 },
                new CartItem { ProductId = product.Id, Quantity = 2 },
            ],
        });

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Save_SameIdempotencyKeyForSameUser_Throws()
    {
        await using var db = await NewContextAsync();
        var user = await AddUserAsync(db);
        db.Orders.AddRange(NewOrder(user, "key-1"), NewOrder(user, "key-1"));

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Save_SameIdempotencyKeyForDifferentUsers_Succeeds()
    {
        await using var db = await NewContextAsync();
        var first = await AddUserAsync(db);
        var second = await AddUserAsync(db);
        db.Orders.AddRange(NewOrder(first, "key-1"), NewOrder(second, "key-1"));

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().NotThrowAsync();
    }

    [Fact]
    public async Task OrderItem_AfterProductChanges_KeepsSnapshot()
    {
        await using var db = await NewContextAsync();
        var user = await AddUserAsync(db);
        var category = new Category { Name = "A", Slug = "a" };
        var product = NewProduct(category, "p");
        var order = NewOrder(user, "key-1");
        order.Items.Add(new OrderItem
        {
            ProductId = product.Id,
            ProductName = product.Name,
            UnitPrice = product.Price,
            Quantity = 2,
            LineTotal = product.Price * 2,
        });
        db.Products.Add(product);
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        product.Name = "Renamed";
        product.Price = 99m;
        await db.SaveChangesAsync();

        var item = await db.OrderItems.AsNoTracking().SingleAsync();
        item.ProductName.Should().Be("Product p");
        item.UnitPrice.Should().Be(10m);
        item.LineTotal.Should().Be(20m);
    }

    [Fact]
    public async Task Delete_ProductReferencedByOrderItem_Throws()
    {
        await using var db = await NewContextAsync();
        var user = await AddUserAsync(db);
        var category = new Category { Name = "A", Slug = "a" };
        var product = NewProduct(category, "p");
        var order = NewOrder(user, "key-1");
        order.Items.Add(new OrderItem
        {
            ProductId = product.Id,
            ProductName = product.Name,
            UnitPrice = product.Price,
            Quantity = 1,
            LineTotal = product.Price,
        });
        db.Products.Add(product);
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        // ExecuteDelete bypasses change tracking, so this checks the database constraint itself.
        await FluentActions.Awaiting(() => db.Products.ExecuteDeleteAsync())
            .Should().ThrowAsync<Npgsql.PostgresException>();
    }

    [Fact]
    public async Task Delete_Cart_RemovesItsItems()
    {
        await using var db = await NewContextAsync();
        var user = await AddUserAsync(db);
        var category = new Category { Name = "A", Slug = "a" };
        var product = NewProduct(category, "p");
        var cart = new Cart { UserId = user.Id, Items = [new CartItem { ProductId = product.Id, Quantity = 1 }] };
        db.Products.Add(product);
        db.Carts.Add(cart);
        await db.SaveChangesAsync();

        db.Carts.Remove(cart);
        await db.SaveChangesAsync();

        (await db.CartItems.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Model_Order_StoresStatusAsStringAndMoneyAs18Dot2()
    {
        await using var db = await NewContextAsync();
        var order = db.Model.FindEntityType(typeof(Order))!;

        order.FindProperty(nameof(Order.Status))!.GetProviderClrType().Should().Be(typeof(string));
        order.FindProperty(nameof(Order.Total))!.GetPrecision().Should().Be(18);
        order.FindProperty(nameof(Order.Total))!.GetScale().Should().Be(2);

        var item = db.Model.FindEntityType(typeof(OrderItem))!;
        item.FindProperty(nameof(OrderItem.ProductName)).Should().NotBeNull();
        item.FindProperty(nameof(OrderItem.UnitPrice))!.GetPrecision().Should().Be(18);
        item.FindProperty(nameof(OrderItem.LineTotal))!.GetScale().Should().Be(2);
    }

    private async Task<AppDbContext> NewContextAsync()
    {
        var provider = await postgres.CreateProviderAsync();
        return provider.GetRequiredService<AppDbContext>();
    }

    private static async Task<ApplicationUser> AddUserAsync(AppDbContext db)
    {
        var user = new ApplicationUser
        {
            Id = Guid.CreateVersion7(),
            UserName = $"{Guid.NewGuid():N}@example.test",
            FullName = "Test User",
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private static Product NewProduct(Category category, string slug) => new()
    {
        Category = category,
        CategoryId = category.Id,
        Name = $"Product {slug}",
        Slug = slug,
        Price = 10m,
        StockQuantity = 5,
    };

    private static Order NewOrder(ApplicationUser user, string key) => new()
    {
        UserId = user.Id,
        IdempotencyKey = key,
        ShippingFullName = "Test User",
        ShippingLine1 = "1 Main St",
        ShippingCity = "Town",
        ShippingPostalCode = "12345",
        ShippingCountry = "US",
    };
}
