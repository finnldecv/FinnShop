using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Api.Tests.Auth;
using Shop.Application.Auth;
using Shop.Domain.Entities;
using Shop.Infrastructure.Identity;
using Shop.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Shop.Api.Tests;

/// <summary>Runs the API in the "Testing" environment (the Development seeder stays off) on a Testcontainers PostgreSQL database.</summary>
public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestPassword = "Correct-horse-9";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16").Build();

    public string UploadsPath { get; } = Path.Combine(Path.GetTempPath(), $"shop-test-uploads-{Guid.NewGuid():N}");

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        // Creating the host also builds the DbContext, so the container must be running first.
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    public new async Task DisposeAsync()
    {
        await _container.DisposeAsync();
        await base.DisposeAsync();
        if (Directory.Exists(UploadsPath))
        {
            Directory.Delete(UploadsPath, recursive: true);
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = _container.GetConnectionString(),
            ["Jwt:Key"] = "test-only-signing-key-0123456789-abcdefghij",
            ["RateLimiting:AuthPermitLimit"] = "1000",
            ["Storage:RootPath"] = UploadsPath,
        }));
        builder.ConfigureServices(services =>
            services.AddControllers().AddApplicationPart(typeof(TestEndpointsController).Assembly));
    }

    /// <summary>A client that keeps no cookies and talks https, like a browser would.</summary>
    public HttpClient CreateApiClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = false,
    });

    public async Task<HttpClient> CreateCustomerClientAsync()
    {
        var client = CreateApiClient();
        var email = $"customer-{Guid.NewGuid():N}@example.test";
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, TestPassword, "Customer"));
        response.EnsureSuccessStatusCode();
        return await WithBearerAsync(client, response);
    }

    public async Task<HttpClient> CreateAdminClientAsync()
    {
        var email = $"admin-{Guid.NewGuid():N}@example.test";
        await using (var scope = Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            if (!await roles.RoleExistsAsync("Admin"))
            {
                await roles.CreateAsync(new IdentityRole<Guid>("Admin"));
            }

            var admin = new ApplicationUser { UserName = email, Email = email, FullName = "Admin" };
            (await users.CreateAsync(admin, TestPassword)).Succeeded.Should().BeTrue();
            await users.AddToRoleAsync(admin, "Admin");
        }

        var client = CreateApiClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, TestPassword));
        response.EnsureSuccessStatusCode();
        return await WithBearerAsync(client, response);
    }

    public async Task<Category> SeedCategoryAsync(string? name = null)
    {
        var unique = Guid.NewGuid().ToString("N")[..8];
        var category = new Category { Name = name ?? $"Cat {unique}", Slug = $"cat-{unique}" };
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return category;
    }

    public async Task<Product> SeedProductAsync(
        Category category,
        string name,
        decimal price = 10m,
        string description = "A product.",
        bool isActive = true,
        DateTimeOffset? createdAt = null,
        int stock = 5)
    {
        var product = new Product
        {
            CategoryId = category.Id,
            Name = name,
            Slug = $"{name.ToLowerInvariant().Replace(' ', '-')}-{Guid.NewGuid().ToString("N")[..6]}",
            Description = description,
            Price = price,
            StockQuantity = stock,
            IsActive = isActive,
            CreatedAt = createdAt ?? DateTimeOffset.UtcNow,
        };
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }

    public async Task UpdateProductAsync(Guid id, Action<Product> change)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var product = await db.Products.SingleAsync(p => p.Id == id);
        change(product);
        await db.SaveChangesAsync();
    }

    private static async Task<HttpClient> WithBearerAsync(HttpClient client, HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);
        return client;
    }
}
