using Microsoft.AspNetCore.Hosting;

namespace SurveySays.Tests;

/// <summary>
/// Production host that creates the first Admin from operator configuration.
/// </summary>
public sealed class FirstAdminWebApplicationFactory : ProductionWebApplicationFactory
{
    public const string FirstAdminEmail = "first-admin@surveysays.test";

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("FirstAdmin:Email", FirstAdminEmail);
        builder.UseSetting("FirstAdmin:Password", Password);
    }
}
