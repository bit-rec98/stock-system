using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using StockSystem.Domain.Entities;
using StockSystem.Infrastructure.Data;

namespace StockSystem.Tests;

public class SummaryTests : IClassFixture<TestWebAppFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly TestWebAppFactory _factory;

    public SummaryTests(TestWebAppFactory factory) => _factory = factory;

    private record Summary(int TotalProducts, decimal TotalInventoryValue);

    [Fact]
    public async Task Summary_requires_authentication()
    {
        var response = await _factory.CreateClient().GetAsync("/api/products/summary");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Summary_covers_every_product_beyond_the_page_size_limit()
    {
        var admin = await _factory.LoginAsAdminAsync();
        var before = await admin.GetFromJsonAsync<Summary>("/api/products/summary", Json);

        const int total = 130;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var category = new Category { Name = $"Sum-{Guid.NewGuid():N}", Description = "d" };
            db.Categories.Add(category);
            await db.SaveChangesAsync();
            for (var i = 0; i < total; i++)
                db.Products.Add(new Product { Name = $"P{i}", Description = "d", SKU = $"SUM-{Guid.NewGuid():N}"[..20], Price = 2.50m, Quantity = 4, CategoryId = category.Id });
            await db.SaveChangesAsync();
        }

        var after = await admin.GetFromJsonAsync<Summary>("/api/products/summary", Json);

        Assert.Equal(before!.TotalProducts + total, after!.TotalProducts);
        Assert.Equal(before.TotalInventoryValue + total * 10m, after.TotalInventoryValue);
    }
}
