using Microsoft.Extensions.Configuration;
using StockSystem.Domain.Common;

namespace StockSystem.Infrastructure.Data;

/// <summary>A showcase account whose credentials are public on purpose.</summary>
public record DemoAccount(string Email, string Password, string Role);

/// <summary>
/// Reads the optional demo accounts from configuration (<c>Seed:Demo:Admin:*</c> and <c>Seed:Demo:Staff:*</c>).
/// Their credentials are shared with every visitor, so the accounts are locked: nobody can change their email
/// or password, and failed sign-ins never lock them out for everyone else.
/// </summary>
public sealed class DemoAccountSet
{
    public static readonly DemoAccountSet None = new(Array.Empty<DemoAccount>());

    public IReadOnlyList<DemoAccount> Accounts { get; }

    public DemoAccountSet(IEnumerable<DemoAccount> accounts) => Accounts = accounts.ToList();

    public static DemoAccountSet FromConfiguration(IConfiguration configuration)
    {
        var accounts = new List<DemoAccount>();
        foreach (var role in new[] { Roles.Admin, Roles.Staff })
        {
            var email = configuration[$"Seed:Demo:{role}:Email"]?.Trim();
            var password = configuration[$"Seed:Demo:{role}:Password"];
            if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrEmpty(password))
                accounts.Add(new DemoAccount(email, password, role));
        }
        return new DemoAccountSet(accounts);
    }

    public bool IsDemo(string? email) =>
        !string.IsNullOrWhiteSpace(email)
        && Accounts.Any(a => string.Equals(a.Email, email.Trim(), StringComparison.OrdinalIgnoreCase));
}
