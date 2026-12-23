using System.Net;

namespace SurveySays.Tests;

/// <summary>
/// Host tests that the public home page describes the games and stored surveys that exist now.
/// </summary>
public class HomePageTests : IClassFixture<FamilyFeudWebApplicationFactory>, IAsyncLifetime
{
    private readonly FamilyFeudWebApplicationFactory factory;

    public HomePageTests(FamilyFeudWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    public async Task InitializeAsync()
    {
        await factory.InitializeAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Index_Anonymous_DescribesCurrentGamesAndAsksToSignIn()
    {
        using var client = factory.CreateAuthenticatedClient();

        var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("survey guessing game", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Ordering Game", html, StringComparison.Ordinal);
        Assert.Contains("Family Feud", html, StringComparison.Ordinal);
        Assert.Contains("stored", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Register or sign in", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Planned capabilities", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Play Ordering Game", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Play Family Feud", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Index_SignedInUser_ShowsPlayLinks()
    {
        using var client = factory.CreateAuthenticatedClient(
            factory.PlayerUserId,
            FamilyFeudWebApplicationFactory.PlayerEmail,
            "User");

        var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Play Ordering Game", html, StringComparison.Ordinal);
        Assert.Contains("Play Family Feud", html, StringComparison.Ordinal);
        Assert.Contains("Answer questions", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Planned capabilities", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Register or sign in", html, StringComparison.Ordinal);
    }
}
