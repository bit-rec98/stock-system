using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StockSystem.Domain.Entities;
using StockSystem.Infrastructure.Data;

namespace StockSystem.Tests;

/// <summary>PostgreSQL compares text case-sensitively; names, SKUs and searches must not.</summary>
public class CaseSensitivityTests : IClassFixture<TestWebAppFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly TestWebAppFactory _factory;

    public CaseSensitivityTests(TestWebAppFactory factory) => _factory = factory;

    private record IdOnly(int Id);
    private record Item(string Sku);
    private record Page(List<Item> Items);

    private static object Product(string name, string sku, int categoryId) => new
    {
        name, description = "d", sku, price = 1m, quantity = 1, categoryId, supplierId = (int?)null, minStockLevel = 1
    };

    private async Task<(HttpClient Admin, int CategoryId, string CategoryName)> ArrangeAsync()
    {
        var admin = await _factory.LoginAsAdminAsync();
        var name = $"Case-{Guid.NewGuid():N}";
        var response = await admin.PostAsJsonAsync("/api/categories", new { name, description = "d" });
        response.EnsureSuccessStatusCode();
        return (admin, (await response.Content.ReadFromJsonAsync<IdOnly>(Json))!.Id, name);
    }

    [Fact]
    public async Task Duplicate_skus_and_category_names_are_rejected_regardless_of_case()
    {
        var (admin, categoryId, categoryName) = await ArrangeAsync();
        var sku = $"AB-{Guid.NewGuid():N}"[..20].ToUpperInvariant();
        (await admin.PostAsJsonAsync("/api/products", Product("First", sku, categoryId))).EnsureSuccessStatusCode();

        var product = await admin.PostAsJsonAsync("/api/products", Product("Second", sku.ToLowerInvariant(), categoryId));
        var category = await admin.PostAsJsonAsync("/api/categories",
            new { name = categoryName.ToUpperInvariant(), description = "d" });

        Assert.Equal(HttpStatusCode.BadRequest, product.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, category.StatusCode);
    }

    [Fact]
    public async Task Product_search_ignores_case()
    {
        var (admin, categoryId, _) = await ArrangeAsync();
        var marker = Guid.NewGuid().ToString("N")[..10];
        (await admin.PostAsJsonAsync("/api/products", Product($"Hammer {marker}", $"S-{marker}", categoryId)))
            .EnsureSuccessStatusCode();

        var page = await admin.GetFromJsonAsync<Page>($"/api/products?searchTerm=HAMMER%20{marker.ToUpperInvariant()}", Json);

        Assert.Single(page!.Items);
    }

    [Fact]
    public async Task The_database_itself_rejects_a_sku_that_differs_only_in_case()
    {
        // Only meaningful on a real database: the in-memory provider has no indexes.
        if (string.IsNullOrEmpty(TestWebAppFactory.DatabaseConnection)) return;

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var category = new Category { Name = $"Db-{Guid.NewGuid():N}", Description = "d" };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        var sku = $"DB-{Guid.NewGuid():N}"[..20].ToUpperInvariant();
        db.Products.Add(new Product { Name = "A", Description = "d", SKU = sku, Price = 1, Quantity = 1, CategoryId = category.Id });
        await db.SaveChangesAsync();

        db.Products.Add(new Product { Name = "B", Description = "d", SKU = sku.ToLowerInvariant(), Price = 1, Quantity = 1, CategoryId = category.Id });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
