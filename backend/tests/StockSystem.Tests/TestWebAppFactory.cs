using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Serilog;
using Serilog.Extensions.Hosting;
using StockSystem.Infrastructure;
using StockSystem.Infrastructure.Data;

namespace StockSystem.Tests;

/// <summary>
/// Boots the real API pipeline with test-only secrets. When TEST_DB_CONNECTION points at a PostgreSQL server,
/// each factory gets its own database there, built by the migrations and dropped afterwards.
/// Without it, an in-memory database is used for quick local runs.
/// </summary>
public class TestWebAppFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "Admin#Test123";

    public const string DemoAdminEmail = "demo-admin@test.local";
    public const string DemoStaffEmail = "demo-staff@test.local";
    public const string DemoPassword = "Demo#Pass123";

    static TestWebAppFactory()
    {
        // Program reads these from the process environment. Values are throwaway and only used in tests.
        Environment.SetEnvironmentVariable("DB_CONNECTION_STRING", "Host=unused;Database=unused");
        Environment.SetEnvironmentVariable("JWT_KEY", "test-only-key-that-is-at-least-32-bytes-long!");
        Environment.SetEnvironmentVariable("JWT_ISSUER", "StockSystem.Tests");
        Environment.SetEnvironmentVariable("JWT_AUDIENCE", "StockSystem.Tests.Users");
        Environment.SetEnvironmentVariable("ADMIN_EMAIL", AdminEmail);
        Environment.SetEnvironmentVariable("ADMIN_PASSWORD", AdminPassword);
        Environment.SetEnvironmentVariable("SEED_SAMPLE_DATA", "false");
        Environment.SetEnvironmentVariable("DEMO_ADMIN_EMAIL", DemoAdminEmail);
        Environment.SetEnvironmentVariable("DEMO_ADMIN_PASSWORD", DemoPassword);
        Environment.SetEnvironmentVariable("DEMO_STAFF_EMAIL", DemoStaffEmail);
        Environment.SetEnvironmentVariable("DEMO_STAFF_PASSWORD", DemoPassword);
        Environment.SetEnvironmentVariable("RateLimit__AuthPermitPerMinute", "1000");
    }

    /// <summary>Everything the request logger writes at Information level or above.</summary>
    public LogCollector Logs { get; } = new();

    private readonly string _databaseName = $"StockTests_{Guid.NewGuid():N}";

    public static string? DatabaseConnection => Environment.GetEnvironmentVariable("TEST_DB_CONNECTION");

    private string ConnectionForThisFactory =>
        new NpgsqlConnectionStringBuilder(DatabaseConnection) { Database = _databaseName }.ConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.ConfigureServices(services =>
        {
            var descriptors = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>)
                         || d.ServiceType == typeof(DbContextOptions)
                         // EF Core 9+ keeps the provider setup in a separate registration.
                         || d.ServiceType == typeof(IDbContextOptionsConfiguration<ApplicationDbContext>))
                .ToList();
            foreach (var d in descriptors) services.Remove(d);

            // A logger per factory: the process-wide Serilog logger is shared, and closed, by parallel test hosts.
            var logger = new LoggerConfiguration().MinimumLevel.Information().WriteTo.Sink(Logs).CreateLogger();
            var diagnostics = new DiagnosticContext(logger);
            services.AddSingleton<Serilog.ILogger>(logger);
            services.AddSingleton(diagnostics);
            services.AddSingleton<IDiagnosticContext>(diagnostics);

            services.AddDbContext<ApplicationDbContext>(o =>
            {
                if (string.IsNullOrEmpty(DatabaseConnection))
                    o.UseInMemoryDatabase(_databaseName);
                else
                    o.UseApplicationPostgres(ConnectionForThisFactory);
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing || string.IsNullOrEmpty(DatabaseConnection)) return;

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionForThisFactory)
            .Options;
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureDeleted();
    }
}
