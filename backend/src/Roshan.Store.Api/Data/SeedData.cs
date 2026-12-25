using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RoshanDbContext>();
        await db.Database.MigrateAsync();

        if (!await db.Categories.AnyAsync())
        {
            db.Categories.AddRange(
                new Category { Name = "خانه", Slug = "home" },
                new Category { Name = "مراقبت", Slug = "care" },
                new Category { Name = "رایحه", Slug = "fragrance" },
                new Category { Name = "نوشت‌افزار", Slug = "stationery" });
            await db.SaveChangesAsync();
        }

        if (!await db.Products.AnyAsync())
        {
            var categories = await db.Categories.ToDictionaryAsync(x => x.Slug);
            db.Products.AddRange(
                new Product { Name = "شمع دست‌ساز عصر نارنج", Slug = "orange-evening-candle", Description = "شمعی دست‌ساز با رایحه‌ای گرم و آرامش‌بخش.", Price = 485000, CompareAtPrice = 620000, Tone = "کرم و سفالی", StockQuantity = 30, IsFeatured = true, CategoryId = categories["home"].Id },
                new Product { Name = "عطر جیبی بعد از باران", Slug = "after-rain-perfume", Description = "رایحه‌ای سبک و دلنشین برای همراهی روزانه.", Price = 690000, Tone = "کهربایی", StockQuantity = 25, IsFeatured = true, CategoryId = categories["fragrance"].Id },
                new Product { Name = "کرم دست ابریشم", Slug = "silk-hand-cream", Description = "بافت لطیف و جذب مناسب برای مراقبت روزانه.", Price = 395000, Tone = "عاجی", StockQuantity = 40, CategoryId = categories["care"].Id },
                new Product { Name = "ماگ سرامیکی دست‌ساز", Slug = "handmade-ceramic-mug", Description = "ماگی ساده و دست‌ساز برای نوشیدنی‌های گرم.", Price = 540000, Tone = "سفالی", StockQuantity = 18, CategoryId = categories["home"].Id },
                new Product { Name = "روغن بدن شکوفه پرتقال", Slug = "orange-blossom-body-oil", Description = "روغن بدن با رایحه شکوفه پرتقال.", Price = 760000, CompareAtPrice = 890000, Tone = "طلایی", StockQuantity = 20, CategoryId = categories["care"].Id },
                new Product { Name = "دفتر یادداشت روزهای روشن", Slug = "bright-days-notebook", Description = "دفتر یادداشت برای ثبت فکرها و برنامه‌ها.", Price = 320000, Tone = "آجری", StockQuantity = 50, CategoryId = categories["stationery"].Id });
            await db.SaveChangesAsync();
        }

        var adminEmail = Environment.GetEnvironmentVariable("ROSHAN_ADMIN_EMAIL")?.Trim().ToLowerInvariant();
        var adminPassword = Environment.GetEnvironmentVariable("ROSHAN_ADMIN_PASSWORD");
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword) &&
            !await db.Customers.AnyAsync(x => x.Email == adminEmail))
        {
            var admin = new Customer { FullName = "Roshan Admin", Email = adminEmail, Role = "Admin" };
            admin.PasswordHash = new PasswordHasher<Customer>().HashPassword(admin, adminPassword);
            db.Customers.Add(admin);
            await db.SaveChangesAsync();
        }
    }
}
