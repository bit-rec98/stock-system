using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace StockSystem.Tests;

public class ValidationTests : IClassFixture<TestWebAppFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly TestWebAppFactory _factory;

    public ValidationTests(TestWebAppFactory factory) => _factory = factory;

    private record IdOnly(int Id);

    private static object Supplier(string name = "Acme", string contactName = "Ann", string email = "ann@acme.test",
        string phone = "1", string address = "Street 1") =>
        new { name, contactName, email, phone, address, isActive = true };

    private static async Task<int> CreateAsync(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<IdOnly>(Json))!.Id;
    }

    private static object[] InvalidSuppliers() => new[]
    {
        Supplier(name: ""),
        Supplier(name: new string('n', 201)),
        Supplier(contactName: ""),
        Supplier(email: "not-an-email"),
        Supplier(phone: new string('1', 51)),
        Supplier(address: new string('a', 501)),
    };

    [Fact]
    public async Task Invalid_suppliers_are_rejected_on_create_and_update()
    {
        var admin = await _factory.LoginAsAdminAsync();
        var id = await CreateAsync(admin, "/api/suppliers", Supplier(name: $"S-{Guid.NewGuid():N}"));

        foreach (var body in InvalidSuppliers())
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/suppliers", body)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"/api/suppliers/{id}", body)).StatusCode);
        }

        var valid = await admin.PutAsJsonAsync($"/api/suppliers/{id}", Supplier(name: $"S-{Guid.NewGuid():N}"));
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
    }

    [Fact]
    public async Task Invalid_category_updates_are_rejected()
    {
        var admin = await _factory.LoginAsAdminAsync();
        var id = await CreateAsync(admin, "/api/categories", new { name = $"C-{Guid.NewGuid():N}", description = "d" });

        foreach (var body in new[]
                 {
                     new { name = "", description = "d", isActive = true },
                     new { name = new string('n', 101), description = "d", isActive = true },
                     new { name = "ok", description = new string('d', 501), isActive = true },
                 })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"/api/categories/{id}", body)).StatusCode);
        }
    }
}
