using Microsoft.EntityFrameworkCore;
using Shop.Application.Catalog;
using Shop.Domain.Entities;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Catalog;

public class ProductAdminService(AppDbContext db, IFileStorage storage, TimeProvider clock) : IProductAdminService
{
    private const string ImageFolder = "products";

    public Task<PagedResult<ProductDto>> ListAsync(ProductQuery query, CancellationToken cancellationToken) =>
        db.Products.AsNoTracking().ToPageAsync(query, cancellationToken);

    public async Task<CatalogResult<ProductDto>> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId, cancellationToken))
        {
            return InvalidCategory();
        }

        var name = request.Name.Trim();
        var product = new Product
        {
            CategoryId = request.CategoryId,
            Name = name,
            Slug = await UniqueSlugAsync(name, null, cancellationToken),
            Description = request.Description.Trim(),
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            CreatedAt = clock.GetUtcNow(),
            UpdatedAt = clock.GetUtcNow(),
        };
        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);

        return await LoadAsync(product.Id, cancellationToken);
    }

    public async Task<CatalogResult<ProductDto>> UpdateAsync(
        Guid id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId, cancellationToken))
        {
            return InvalidCategory();
        }

        var name = request.Name.Trim();
        if (request.RegenerateSlug && name != product.Name)
        {
            product.Slug = await UniqueSlugAsync(name, product.Id, cancellationToken);
        }

        product.Name = name;
        product.Description = request.Description.Trim();
        product.Price = request.Price;
        product.StockQuantity = request.StockQuantity;
        product.CategoryId = request.CategoryId;
        product.IsActive = request.IsActive ?? product.IsActive;
        product.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);

        return await LoadAsync(id, cancellationToken);
    }

    public async Task<CatalogResult<ProductDto>> DeactivateAsync(Guid id, CancellationToken cancellationToken)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        product.IsActive = false;
        product.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);

        return await LoadAsync(id, cancellationToken);
    }

    public async Task<CatalogResult<ProductDto>> SetImageAsync(
        Guid id, ProductImageUpload image, CancellationToken cancellationToken)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        // Read one byte past the limit so an oversized file is detected without buffering all of it.
        using var buffer = new MemoryStream();
        await image.Content.CopyToAsync(new LimitedWriteStream(buffer, ImageFormat.MaxBytes + 1), cancellationToken);
        if (buffer.Length > ImageFormat.MaxBytes)
        {
            return InvalidImage("Image must be 2 MB or smaller.");
        }

        var detected = ImageFormat.Detect(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
        if (detected is null || !string.Equals(detected.ContentType, image.ContentType, StringComparison.OrdinalIgnoreCase))
        {
            return InvalidImage("Image must be a JPEG, PNG, or WebP file.");
        }

        buffer.Position = 0;
        var newPath = await storage.SaveAsync(ImageFolder, detected.Extension, buffer, cancellationToken);
        var oldPath = product.ImagePath;

        product.ImagePath = newPath;
        product.UpdatedAt = clock.GetUtcNow();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(newPath, CancellationToken.None);
            throw;
        }

        if (oldPath is not null)
        {
            await storage.DeleteAsync(oldPath, cancellationToken);
        }

        return await LoadAsync(id, cancellationToken);
    }

    private async Task<CatalogResult<ProductDto>> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var dto = await db.Products.AsNoTracking().Where(p => p.Id == id).SelectDto().SingleAsync(cancellationToken);
        return new CatalogResult<ProductDto>(CatalogStatus.Success, dto);
    }

    private async Task<string> UniqueSlugAsync(string name, Guid? excludeId, CancellationToken cancellationToken)
    {
        var baseSlug = Slugger.Slugify(name);
        var taken = (await db.Products
                .Where(p => p.Id != excludeId && (p.Slug == baseSlug || p.Slug.StartsWith(baseSlug + "-")))
                .Select(p => p.Slug)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var slug = baseSlug;
        for (var n = 2; taken.Contains(slug); n++)
        {
            slug = $"{baseSlug}-{n}";
        }

        return slug;
    }

    private static CatalogResult<ProductDto> NotFound() => new(CatalogStatus.NotFound, Message: "Product not found.");

    private static CatalogResult<ProductDto> InvalidCategory() =>
        new(CatalogStatus.InvalidCategory, Message: "Category does not exist.");

    private static CatalogResult<ProductDto> InvalidImage(string message) => new(CatalogStatus.InvalidImage, Message: message);
}
