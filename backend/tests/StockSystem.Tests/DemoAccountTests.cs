using System.Net;
using System.Net.Http.Json;

namespace StockSystem.Tests;

public class DemoAccountTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public DemoAccountTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Demo_admin_has_the_admin_role()
    {
        var demoAdmin = await _factory.LoginAsync(TestWebAppFactory.DemoAdminEmail, TestWebAppFactory.DemoPassword);
        Assert.Equal(HttpStatusCode.OK, (await demoAdmin.GetAsync("/api/users")).StatusCode);
    }

    [Fact]
    public async Task Demo_staff_can_work_with_products_but_not_delete_or_manage_users()
    {
        var demoStaff = await _factory.LoginAsync(TestWebAppFactory.DemoStaffEmail, TestWebAppFactory.DemoPassword);

        Assert.Equal(HttpStatusCode.OK, (await demoStaff.GetAsync("/api/products")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await demoStaff.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await demoStaff.DeleteAsync("/api/products/1")).StatusCode);
    }

    [Theory]
    [InlineData(TestWebAppFactory.DemoAdminEmail)]
    [InlineData(TestWebAppFactory.DemoStaffEmail)]
    public async Task Demo_credentials_cannot_be_changed(string email)
    {
        var demo = await _factory.LoginAsync(email, TestWebAppFactory.DemoPassword);

        var password = await demo.PostAsJsonAsync("/api/auth/change-password", new
        {
            currentPassword = TestWebAppFactory.DemoPassword,
            newPassword = "Other#Pass456",
            confirmNewPassword = "Other#Pass456"
        });
        Assert.Equal(HttpStatusCode.BadRequest, password.StatusCode);

        var mail = await demo.PostAsJsonAsync("/api/auth/change-email", new
        {
            newEmail = $"moved-{Guid.NewGuid():N}@test.local",
            currentPassword = TestWebAppFactory.DemoPassword
        });
        Assert.Equal(HttpStatusCode.BadRequest, mail.StatusCode);

        // Still the same credentials afterwards.
        await _factory.LoginAsync(email, TestWebAppFactory.DemoPassword);
    }

    [Fact]
    public async Task Wrong_passwords_never_lock_a_demo_account()
    {
        var client = _factory.CreateClient();
        for (var i = 0; i < 8; i++)
        {
            var bad = await client.PostAsJsonAsync("/api/auth/login",
                new { email = TestWebAppFactory.DemoStaffEmail, password = "Wrong-pass1" });
            Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode);
        }

        await _factory.LoginAsync(TestWebAppFactory.DemoStaffEmail, TestWebAppFactory.DemoPassword);
    }

    [Fact]
    public async Task Regular_accounts_are_still_locked_after_failures()
    {
        // Guards against the demo exemption leaking to everyone.
        var admin = await _factory.LoginAsAdminAsync();
        var email = $"reg-{Guid.NewGuid():N}@test.local";
        await _factory.CreateUserAndLoginAsync(admin, "Staff", email);

        var client = _factory.CreateClient();
        for (var i = 0; i < 5; i++)
            await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Wrong-pass1" });

        var good = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Passw0rd!x" });
        Assert.Equal(HttpStatusCode.Unauthorized, good.StatusCode);
    }
}
