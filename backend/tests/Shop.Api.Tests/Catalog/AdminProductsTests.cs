using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Application.Catalog;

namespace Shop.Api.Tests.Catalog;

[Collection(ApiCollection.Name)]
public class AdminProductsTests(ApiFixture factory)
{
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0];
    private static readonly byte[] WebpBytes = [.. "RIFF"u8, 0, 0, 0, 0, .. "WEBPVP8 "u8];

    private const string SomeId = "00000000-0000-0000-0000-000000000001";

    private static CreateProductRequest NewProduct(Guid categoryId, string name = "Wool Hat") =>
        new(name, "Warm.", 19.99m, 10, categoryId);

    private static UpdateProductRequest ToUpdate(ProductDto p, string? name = null, bool regenerate = false, bool? active = null) =>
        new(name ?? p.Name, p.Description, p.Price, p.StockQuantity, p.CategoryId, regenerate, active);

    private static async Task<ProductDto> CreateAsync(HttpClient admin, Guid categoryId, string name = "Wool Hat")
    {
        var response = await admin.PostAsJsonAsync("/api/admin/products", NewProduct(categoryId, name));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<ProductDto>())!;
    }

    private static MultipartFormDataContent FileContent(byte[] bytes, string contentType, string fileName = "photo.png")
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent { { file, "file", fileName } };
    }

    private static HttpRequestMessage Request(string method, string path, bool json) => new(new HttpMethod(method), path)
    {
        Content = json ? JsonContent.Create(new { }) : null,
    };

    // --- access control ---

    public static TheoryData<string, string, bool> AdminEndpoints => new()
    {
        { "GET", "/api/admin/products", false },
        { "POST", "/api/admin/products", true },
        { "PUT", $"/api/admin/products/{SomeId}", true },
        { "DELETE", $"/api/admin/products/{SomeId}", false },
        { "POST", $"/api/admin/products/{SomeId}/image", false },
    };

    [Theory]
    [MemberData(nameof(AdminEndpoints))]
    public async Task AdminEndpoint_Anonymous_ReturnsUnauthorized(string method, string path, bool json)
    {
        var response = await factory.CreateApiClient().SendAsync(Request(method, path, json));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(AdminEndpoints))]
    public async Task AdminEndpoint_Customer_ReturnsForbidden(string method, string path, bool json)
    {
        var customer = await factory.CreateCustomerClientAsync();

        var response = await customer.SendAsync(Request(method, path, json));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // --- list ---

    [Fact]
    public async Task List_AsAdmin_IncludesInactiveProducts()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        await factory.SeedProductAsync(category, "Active");
        await factory.SeedProductAsync(category, "Inactive", isActive: false);

        var page = await admin.GetFromJsonAsync<PagedResult<ProductDto>>($"/api/admin/products?category={category.Slug}&sort=name");

        page!.Items.Select(p => (p.Name, p.IsActive)).Should().Equal(("Active", true), ("Inactive", false));
        page.TotalCount.Should().Be(2);
    }

    // --- create ---

    [Fact]
    public async Task Create_ValidRequest_ReturnsCreatedWithGeneratedSlug()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var name = $"Wool Hat & Scarf {Guid.NewGuid().ToString("N")[..6]}!";

        var response = await admin.PostAsJsonAsync("/api/admin/products", NewProduct(category.Id, $"  {name}  "));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var product = await response.Content.ReadFromJsonAsync<ProductDto>();
        product!.Name.Should().Be(name);
        product.Slug.Should().MatchRegex("^wool-hat-scarf-[0-9a-f]{6}$");
        product.IsActive.Should().BeTrue();
        product.CategoryName.Should().Be(category.Name);
        response.Headers.Location!.ToString().Should().EndWith($"/api/products/{product.Slug}");
    }

    [Fact]
    public async Task Create_SameNameTwice_MakesSlugUnique()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var name = $"Twin {Guid.NewGuid():N}";

        var first = await CreateAsync(admin, category.Id, name);
        var second = await CreateAsync(admin, category.Id, name);
        var third = await CreateAsync(admin, category.Id, name);

        second.Slug.Should().Be($"{first.Slug}-2");
        third.Slug.Should().Be($"{first.Slug}-3");
    }

    [Theory]
    [InlineData("", "10", 1)]
    [InlineData("Ok", "0", 1)]
    [InlineData("Ok", "-5", 1)]
    [InlineData("Ok", "10", -1)]
    [InlineData("Ok", "10.999", 1)]
    public async Task Create_InvalidValues_ReturnsBadRequest(string name, string price, int stock)
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();

        var response = await admin.PostAsJsonAsync("/api/admin/products",
            new CreateProductRequest(name, "d", decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture), stock, category.Id));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_NameLongerThan200_ReturnsBadRequest()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();

        var response = await admin.PostAsJsonAsync("/api/admin/products", NewProduct(category.Id, new string('a', 201)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_UnknownCategory_ReturnsBadRequest()
    {
        var admin = await factory.CreateAdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/admin/products", NewProduct(Guid.NewGuid()));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // --- update ---

    [Fact]
    public async Task Update_ChangedName_KeepsSlugUnlessRegenerateRequested()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var product = await CreateAsync(admin, category.Id, $"Old {Guid.NewGuid():N}");
        var newName = $"Fresh {Guid.NewGuid().ToString("N")[..8]}";

        var kept = await admin.PutAsJsonAsync($"/api/admin/products/{product.Id}", ToUpdate(product, "Brand New Name"));
        var keptDto = await kept.Content.ReadFromJsonAsync<ProductDto>();
        var regenerated = await admin.PutAsJsonAsync($"/api/admin/products/{product.Id}",
            ToUpdate(keptDto!, newName, regenerate: true));
        var regeneratedDto = await regenerated.Content.ReadFromJsonAsync<ProductDto>();

        keptDto!.Name.Should().Be("Brand New Name");
        keptDto.Slug.Should().Be(product.Slug);
        regeneratedDto!.Slug.Should().Be(newName.ToLowerInvariant().Replace(' ', '-'));
    }

    [Fact]
    public async Task Update_RegenerateWithoutNameChange_KeepsSlug()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var product = await CreateAsync(admin, category.Id, $"Same {Guid.NewGuid():N}");

        var response = await admin.PutAsJsonAsync($"/api/admin/products/{product.Id}", ToUpdate(product, regenerate: true));

        (await response.Content.ReadFromJsonAsync<ProductDto>())!.Slug.Should().Be(product.Slug);
    }

    [Fact]
    public async Task Update_ChangesPriceStockAndCategory()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var other = await factory.SeedCategoryAsync();
        var product = await CreateAsync(admin, category.Id);

        var response = await admin.PutAsJsonAsync($"/api/admin/products/{product.Id}",
            new UpdateProductRequest(product.Name, "New text", 99.5m, 3, other.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<ProductDto>();
        (updated!.Price, updated.StockQuantity, updated.CategoryId, updated.Description)
            .Should().Be((99.5m, 3, other.Id, "New text"));
    }

    [Fact]
    public async Task Update_IsActiveTrue_ReactivatesDeletedProduct()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var product = await CreateAsync(admin, category.Id);
        await admin.DeleteAsync($"/api/admin/products/{product.Id}");

        var response = await admin.PutAsJsonAsync($"/api/admin/products/{product.Id}", ToUpdate(product, active: true));

        (await response.Content.ReadFromJsonAsync<ProductDto>())!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Update_MissingProduct_ReturnsNotFound()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();

        var response = await admin.PutAsJsonAsync($"/api/admin/products/{Guid.NewGuid()}",
            new UpdateProductRequest("X", "d", 1m, 1, category.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_InvalidValues_ReturnsBadRequest()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var product = await CreateAsync(admin, category.Id);

        var response = await admin.PutAsJsonAsync($"/api/admin/products/{product.Id}",
            new UpdateProductRequest("", "d", 0m, -1, category.Id));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // --- delete ---

    [Fact]
    public async Task Delete_ExistingProduct_SoftDeletesAndHidesItPublicly()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var product = await CreateAsync(admin, category.Id);

        var response = await admin.DeleteAsync($"/api/admin/products/{product.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await factory.CreateApiClient().GetAsync($"/api/products/{product.Slug}")).StatusCode
            .Should().Be(HttpStatusCode.NotFound);
        var adminList = await admin.GetFromJsonAsync<PagedResult<ProductDto>>($"/api/admin/products?category={category.Slug}");
        adminList!.Items.Should().ContainSingle().Which.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Delete_MissingProduct_ReturnsNotFound()
    {
        var admin = await factory.CreateAdminClientAsync();

        var response = await admin.DeleteAsync($"/api/admin/products/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // --- image upload ---

    [Theory]
    [InlineData("image/png", "png")]
    [InlineData("image/jpeg", "jpeg")]
    [InlineData("image/webp", "webp")]
    public async Task UploadImage_ValidImage_StoresFileAndServesItWithLongCache(string contentType, string kind)
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var product = await CreateAsync(admin, category.Id);
        var bytes = kind switch { "png" => PngBytes, "jpeg" => JpegBytes, _ => WebpBytes };

        var response = await admin.PostAsync($"/api/admin/products/{product.Id}/image", FileContent(bytes, contentType));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<ProductDto>();
        updated!.ImageUrl.Should().StartWith("/uploads/products/");

        var file = await factory.CreateApiClient().GetAsync(updated.ImageUrl);
        file.StatusCode.Should().Be(HttpStatusCode.OK);
        file.Headers.CacheControl!.MaxAge.Should().BeGreaterThan(TimeSpan.FromDays(30));
        (await file.Content.ReadAsByteArrayAsync()).Should().Equal(bytes);
    }

    [Fact]
    public async Task UploadImage_Replacement_DeletesOldFile()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var product = await CreateAsync(admin, category.Id);
        var first = await (await admin.PostAsync($"/api/admin/products/{product.Id}/image", FileContent(PngBytes, "image/png")))
            .Content.ReadFromJsonAsync<ProductDto>();

        var second = await (await admin.PostAsync($"/api/admin/products/{product.Id}/image", FileContent(JpegBytes, "image/jpeg")))
            .Content.ReadFromJsonAsync<ProductDto>();

        second!.ImageUrl.Should().NotBe(first!.ImageUrl);
        File.Exists(Path.Combine(factory.UploadsPath, first.ImageUrl!["/uploads/".Length..])).Should().BeFalse();
        File.Exists(Path.Combine(factory.UploadsPath, second.ImageUrl!["/uploads/".Length..])).Should().BeTrue();
    }

    [Theory]
    [InlineData("image/gif")]
    [InlineData("text/plain")]
    [InlineData("image/jpeg")] // PNG bytes labelled as JPEG
    public async Task UploadImage_WrongTypeOrMismatchedContentType_ReturnsBadRequest(string contentType)
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var product = await CreateAsync(admin, category.Id);

        var response = await admin.PostAsync($"/api/admin/products/{product.Id}/image", FileContent(PngBytes, contentType));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UploadImage_NotAnImageDespiteImageContentType_ReturnsBadRequest()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var product = await CreateAsync(admin, category.Id);

        var response = await admin.PostAsync($"/api/admin/products/{product.Id}/image",
            FileContent("<script>alert(1)</script>"u8.ToArray(), "image/png", "evil.png"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await admin.GetFromJsonAsync<PagedResult<ProductDto>>($"/api/admin/products?category={category.Slug}"))!
            .Items.Single().ImageUrl.Should().BeNull();
    }

    [Fact]
    public async Task UploadImage_LargerThanTwoMegabytes_ReturnsBadRequest()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var product = await CreateAsync(admin, category.Id);
        var oversized = new byte[ImageFormat.MaxBytes + 1];
        PngBytes.CopyTo(oversized, 0);

        var response = await admin.PostAsync($"/api/admin/products/{product.Id}/image", FileContent(oversized, "image/png"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UploadImage_ExactlyTwoMegabytes_IsAccepted()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var product = await CreateAsync(admin, category.Id);
        var file = new byte[ImageFormat.MaxBytes];
        PngBytes.CopyTo(file, 0);

        var response = await admin.PostAsync($"/api/admin/products/{product.Id}/image", FileContent(file, "image/png"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UploadImage_NoFile_ReturnsBadRequest()
    {
        var admin = await factory.CreateAdminClientAsync();
        var category = await factory.SeedCategoryAsync();
        var product = await CreateAsync(admin, category.Id);

        var response = await admin.PostAsync($"/api/admin/products/{product.Id}/image", new MultipartFormDataContent());

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UploadImage_MissingProduct_ReturnsNotFound()
    {
        var admin = await factory.CreateAdminClientAsync();

        var response = await admin.PostAsync($"/api/admin/products/{Guid.NewGuid()}/image", FileContent(PngBytes, "image/png"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
