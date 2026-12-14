using StockSystem.Infrastructure;

namespace StockSystem.Tests;

public class ConnectionStringTests
{
    private const string Secret = "s3cretPassword";

    [Theory]
    [InlineData($"postgresql://app:{Secret}@db.example.test/stock?sslmode=require")]
    [InlineData($"'Host=db.example.test;Password={Secret}'")]
    [InlineData($"Host=db.example.test;Password={Secret};Port=not-a-number")]
    public void Malformed_connection_strings_fail_without_revealing_the_value(string value)
    {
        var error = Assert.Throws<InvalidOperationException>(() => DependencyInjection.EnsureValidConnectionString(value));

        // ToString() is what ends up in the log, including any inner exception.
        Assert.DoesNotContain(Secret, error.ToString());
    }

    [Fact]
    public void A_key_value_connection_string_is_accepted()
    {
        DependencyInjection.EnsureValidConnectionString(
            $"Host=db.example.test;Database=stock;Username=app;Password={Secret};SSL Mode=VerifyFull;Channel Binding=Require");
    }
}
