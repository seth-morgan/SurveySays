using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SurveySays.Data;

namespace SurveySays.Tests;

/// <summary>
/// Host tests for demo-user refusal, first Admin bootstrap, and forwarded-proxy configuration.
/// </summary>
public class SecurityLaunchTests
{
    [Fact]
    public async Task ProductionStartup_DoesNotSeedDemoUsers()
    {
        await using var factory = new ProductionWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        Assert.Null(await userManager.FindByEmailAsync("admin@surveysays.org"));
        Assert.Empty(await userManager.GetUsersInRoleAsync("Admin"));
    }

    [Fact]
    public async Task RecreateAndSeedAsync_Production_IsRefused()
    {
        await using var factory = new ProductionWebApplicationFactory();
        using var scope = factory.Services.CreateScope();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => DbInitializerAndSeeder.RecreateAndSeedAsync(scope.ServiceProvider));

        Assert.Contains("Development", error.Message);
    }

    [Fact]
    public async Task FirstAdminBootstrap_Production_CreatesConfiguredAdmin()
    {
        await using var factory = new FirstAdminWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var admin = await userManager.FindByEmailAsync(FirstAdminWebApplicationFactory.FirstAdminEmail);
        Assert.NotNull(admin);
        Assert.True(await userManager.IsInRoleAsync(admin, "Admin"));
        Assert.True(await userManager.IsInRoleAsync(admin, "User"));
        Assert.Null(await userManager.FindByEmailAsync("admin@surveysays.org"));
    }

    [Fact]
    public async Task FirstAdminBootstrap_PromotesRegisteredUserWhenNoAdminExists()
    {
        await using var factory = new ProductionWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = new ApplicationUser
        {
            UserName = "promote@surveysays.test",
            Email = "promote@surveysays.test",
            EmailConfirmed = true
        };
        var createResult = await userManager.CreateAsync(user, FamilyFeudWebApplicationFactory.Password);
        Assert.True(createResult.Succeeded);
        await userManager.AddToRoleAsync(user, "User");

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [FirstAdminBootstrap.EmailKey] = user.Email
            })
            .Build();

        await FirstAdminBootstrap.EnsureAsync(new OverlayServiceProvider(scope.ServiceProvider, configuration));

        var promoted = await userManager.FindByEmailAsync(user.Email);
        Assert.NotNull(promoted);
        Assert.True(await userManager.IsInRoleAsync(promoted, "Admin"));
    }

    [Fact]
    public void ForwardedHeadersSetup_TrustsOnlyConfiguredProxies()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [ForwardedHeadersSetup.KnownProxiesKey] = "203.0.113.10"
            })
            .Build();

        var options = ForwardedHeadersSetup.CreateOptions(configuration);

        Assert.Single(options.KnownProxies);
        Assert.Equal(IPAddress.Parse("203.0.113.10"), options.KnownProxies[0]);
        Assert.Empty(options.KnownIPNetworks);
    }

    [Fact]
    public void ForwardedHeadersSetup_EmptyConfigurationTrustsNoProxy()
    {
        var options = ForwardedHeadersSetup.CreateOptions(new ConfigurationBuilder().Build());

        Assert.Empty(options.KnownProxies);
        Assert.Empty(options.KnownIPNetworks);
    }

    [Fact]
    public async Task ProductionHost_StartsWithForwardedHeadersConfigured()
    {
        await using var factory = new ProductionWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/");
        Assert.True(
            response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Redirect or HttpStatusCode.TemporaryRedirect or HttpStatusCode.MovedPermanently,
            $"Unexpected status {response.StatusCode}.");
    }

    private sealed class OverlayServiceProvider : IServiceProvider
    {
        private readonly IServiceProvider inner;
        private readonly IConfiguration configuration;

        public OverlayServiceProvider(IServiceProvider inner, IConfiguration configuration)
        {
            this.inner = inner;
            this.configuration = configuration;
        }

        public object? GetService(Type serviceType)
        {
            if (serviceType == typeof(IConfiguration))
            {
                return configuration;
            }

            return inner.GetService(serviceType);
        }
    }
}
