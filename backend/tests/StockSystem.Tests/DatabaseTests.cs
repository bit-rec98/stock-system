using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StockSystem.Domain.Entities;
using StockSystem.Infrastructure.Data;

namespace StockSystem.Tests;

public class DatabaseTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public DatabaseTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public void Ci_runs_against_a_real_database_engine()
    {
        // Guards against CI silently falling back to the in-memory provider.
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true") return;

        using var scope = _factory.Services.CreateScope();
        Assert.True(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.IsSqlServer());
    }

    [Fact]
    public async Task Sample_data_seeds_an_empty_database_and_can_run_twice()
    {
        using var scope = _factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<ApplicationDbContext>();
        var options = new SeedOptions(null, null, SeedSampleData: true);

        for (var run = 0; run < 2; run++)
        {
            await DbInitializer.SeedAsync(db,
                services.GetRequiredService<UserManager<ApplicationUser>>(),
                services.GetRequiredService<RoleManager<IdentityRole>>(),
                options);
        }

        Assert.Equal(8, await db.Categories.CountAsync());
        Assert.Equal(3, await db.Suppliers.CountAsync());
        Assert.Equal(18, await db.Products.CountAsync());
    }
}
