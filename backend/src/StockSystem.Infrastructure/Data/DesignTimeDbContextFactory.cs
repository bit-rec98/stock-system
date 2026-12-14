using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace StockSystem.Infrastructure.Data;

/// <summary>
/// Used only by `dotnet ef` to build the model and generate migrations without starting the API.
/// The connection string is a placeholder; no connection is opened when adding a migration.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")
            ?? "Host=localhost;Database=stock_system;Username=design;Password=design";

        var builder = new DbContextOptionsBuilder<ApplicationDbContext>();
        builder.UseApplicationPostgres(connection);

        return new ApplicationDbContext(builder.Options);
    }
}
