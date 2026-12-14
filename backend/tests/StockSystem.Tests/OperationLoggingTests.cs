using System.Net;
using System.Net.Http.Json;

namespace StockSystem.Tests;

public class OperationLoggingTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public OperationLoggingTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Each_operation_is_logged_with_outcome_user_and_request_id()
    {
        var admin = await _factory.LoginAsAdminAsync();

        var response = await admin.PostAsJsonAsync("/api/categories",
            new { name = $"Log-{Guid.NewGuid():N}", description = "d" });
        var requestId = response.Headers.GetValues("X-Request-Id").Single();

        var line = await _factory.Logs.LineContaining($"request {requestId}");
        Assert.StartsWith("[Information] Categories.Create: POST /api/categories -> 201", line);
        Assert.Contains("role Admin", line);
        Assert.DoesNotContain("anonymous", line);
    }

    [Fact]
    public async Task Failed_logins_are_warnings_with_the_client_but_without_credentials()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new { email = "someone@secret.test", password = "Sup3rSecretValue" });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var line = await _factory.Logs.LineContaining("-> 401");
        Assert.StartsWith("[Warning] Auth.Login: POST /api/auth/login -> 401", line);
        Assert.Contains("user anonymous", line);
        Assert.Contains("client", line);
        Assert.DoesNotContain("someone@secret.test", _factory.Logs.All);
        Assert.DoesNotContain("Sup3rSecretValue", _factory.Logs.All);
    }

    [Fact]
    public async Task Query_strings_and_tokens_are_not_logged_and_paths_cannot_forge_lines()
    {
        var admin = await _factory.LoginAsAdminAsync();
        var token = admin.DefaultRequestHeaders.Authorization!.Parameter!;

        await admin.GetAsync("/api/users?searchTerm=private-person");
        await admin.GetAsync("/api/nothing%0AFAKE-LINE");

        await _factory.Logs.LineContaining("Users.GetAll:");
        var unmatched = await _factory.Logs.LineContaining("FAKE-LINE");
        Assert.Contains("/api/nothing_FAKE-LINE ->", unmatched);
        Assert.DoesNotContain("private-person", _factory.Logs.All);
        Assert.DoesNotContain(token, _factory.Logs.All);
    }

    [Fact]
    public async Task Health_probes_are_not_logged_at_production_level()
    {
        var client = _factory.CreateClient();
        await client.GetAsync("/health");
        await client.GetAsync("/api/products");

        await _factory.Logs.LineContaining("Products.GetAll:");
        Assert.DoesNotContain("/health", _factory.Logs.All);
    }
}
