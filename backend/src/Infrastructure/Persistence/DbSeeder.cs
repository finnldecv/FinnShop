using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Shop.Domain.Entities;
using Shop.Infrastructure.Identity;

namespace Shop.Infrastructure.Persistence;

/// <summary>Seeds roles, the admin user, categories, and products. Safe to run repeatedly.</summary>
public class DbSeeder(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    IConfiguration configuration,
    ILogger<DbSeeder> logger)
{
    public const string AdminRole = "Admin";
    public const string CustomerRole = "Customer";

    private static readonly (string Name, string Slug)[] Categories =
    [
        ("Tops", "tops"),
        ("Bottoms", "bottoms"),
        ("Dresses", "dresses"),
        ("Outerwear", "outerwear"),
        ("Shoes", "shoes"),
    ];

    private static readonly (string Category, string Name, string Description, decimal Price, int Stock)[] Products =
    [
        ("tops", "Classic White Tee", "Soft organic cotton crew-neck t-shirt.", 19.99m, 120),
        ("tops", "Striped Breton Shirt", "Long-sleeve navy and white striped shirt.", 34.50m, 60),
        ("tops", "Oxford Button-Down", "Relaxed-fit cotton oxford shirt.", 49.00m, 45),
        ("tops", "Merino Crew Sweater", "Lightweight merino wool sweater.", 79.00m, 30),
        ("bottoms", "Slim Fit Chinos", "Stretch cotton chinos in khaki.", 54.90m, 70),
        ("bottoms", "Straight Leg Jeans", "Mid-rise jeans in dark indigo denim.", 69.00m, 80),
        ("bottoms", "Pleated Midi Skirt", "Flowing pleated skirt in sage green.", 44.00m, 35),
        ("bottoms", "Jogger Sweatpants", "Brushed fleece joggers with tapered legs.", 39.95m, 90),
        ("dresses", "Linen Wrap Dress", "Breathable linen wrap dress for summer.", 89.00m, 25),
        ("dresses", "Floral Sundress", "Lightweight cotton sundress with a floral print.", 64.50m, 40),
        ("dresses", "Black Evening Dress", "Fitted knee-length dress in crepe.", 129.00m, 15),
        ("outerwear", "Waxed Cotton Jacket", "Water-resistant jacket with corduroy collar.", 149.00m, 20),
        ("outerwear", "Wool Overcoat", "Single-breasted overcoat in charcoal wool blend.", 219.00m, 12),
        ("outerwear", "Packable Rain Shell", "Ultralight waterproof shell that folds into its pocket.", 99.00m, 50),
        ("outerwear", "Quilted Vest", "Insulated vest for layering.", 74.00m, 38),
        ("shoes", "White Leather Sneakers", "Minimal low-top sneakers in smooth leather.", 95.00m, 55),
        ("shoes", "Suede Chelsea Boots", "Sand suede boots with elastic side panels.", 139.00m, 22),
        ("shoes", "Canvas Slip-Ons", "Everyday slip-on shoes in navy canvas.", 42.00m, 75),
        ("shoes", "Trail Running Shoes", "Grippy, cushioned shoes for rough terrain.", 118.00m, 28),
        ("shoes", "Leather Loafers", "Classic penny loafers in brown leather.", 125.00m, 18),
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync();
        await SeedAdminAsync();
        await SeedCatalogAsync(cancellationToken);
    }

    private async Task SeedRolesAsync()
    {
        foreach (var role in new[] { AdminRole, CustomerRole })
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            EnsureSucceeded(result, $"create role {role}");
        }
    }

    private async Task SeedAdminAsync()
    {
        var email = configuration["Seed:AdminEmail"];
        var password = configuration["Seed:AdminPassword"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("Seed:AdminEmail or Seed:AdminPassword is not set; skipping admin user.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                Id = Guid.CreateVersion7(),
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "Administrator",
            };
            EnsureSucceeded(await userManager.CreateAsync(admin, password), "create admin user");
        }

        if (!await userManager.IsInRoleAsync(admin, AdminRole))
        {
            EnsureSucceeded(await userManager.AddToRoleAsync(admin, AdminRole), "add admin to Admin role");
        }
    }

    private async Task SeedCatalogAsync(CancellationToken cancellationToken)
    {
        var categories = await db.Categories.ToDictionaryAsync(c => c.Slug, cancellationToken);
        foreach (var (name, slug) in Categories)
        {
            if (categories.ContainsKey(slug))
            {
                continue;
            }

            var category = new Category { Name = name, Slug = slug };
            db.Categories.Add(category);
            categories[slug] = category;
        }

        var existingSlugs = (await db.Products.Select(p => p.Slug).ToListAsync(cancellationToken)).ToHashSet();
        foreach (var (categorySlug, name, description, price, stock) in Products)
        {
            var slug = Slugify(name);
            if (!existingSlugs.Add(slug))
            {
                continue;
            }

            db.Products.Add(new Product
            {
                CategoryId = categories[categorySlug].Id,
                Name = name,
                Slug = slug,
                Description = description,
                Price = price,
                StockQuantity = stock,
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static string Slugify(string name) =>
        string.Join('-', name.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static void EnsureSucceeded(IdentityResult result, string action)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Seeding failed to {action}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }
    }
}
