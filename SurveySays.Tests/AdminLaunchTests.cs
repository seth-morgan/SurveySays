using System.Net;
using Microsoft.Extensions.DependencyInjection;
using SurveySays.Data;

namespace SurveySays.Tests;

/// <summary>
/// Host tests for launch-sensitive admin database actions.
/// </summary>
public class AdminLaunchTests
{
    [Fact]
    public async Task DatabaseDashboard_Development_ShowsRecreateForm()
    {
        await using var factory = new FamilyFeudWebApplicationFactory();
        await factory.InitializeAsync();

        using var client = factory.CreateAuthenticatedClient(
            factory.AdminUserId,
            FamilyFeudWebApplicationFactory.AdminEmail,
            "Admin",
            "User");

        var response = await client.GetAsync("/Admin/DatabaseDashboard");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("Recreate and reseed database", html);
    }

    [Fact]
    public async Task RecreateDatabase_Production_IsNotFound()
    {
        await using var factory = new ProductionWebApplicationFactory();
        await factory.InitializeAsync();

        using var client = factory.CreateAuthenticatedClient(
            factory.AdminUserId,
            FamilyFeudWebApplicationFactory.AdminEmail,
            "Admin",
            "User");

        var dashboard = await client.GetAsync("/Admin/DatabaseDashboard");
        dashboard.EnsureSuccessStatusCode();
        var html = await dashboard.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Recreate and reseed database", html);

        var tokenPage = await client.GetAsync("/Identity/Account/Login");
        tokenPage.EnsureSuccessStatusCode();
        var tokenHtml = await tokenPage.Content.ReadAsStringAsync();
        var token = AntiforgeryTestHelper.GetRequestVerificationToken(tokenHtml);

        var content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token)
        ]);
        var response = await client.PostAsync("/Admin/RecreateDatabase", content);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(await db.Database.CanConnectAsync());
    }
}
