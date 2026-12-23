using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SurveySays.Services;

namespace SurveySays.Tests;

/// <summary>
/// Hosts the app with a fake Groq service so categorization tests never call the real API.
/// </summary>
public class CategorizationWebApplicationFactory : FamilyFeudWebApplicationFactory
{
    public FakeGroqCategorizationService Groq { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IGroqCategorizationService>();
            services.AddSingleton<IGroqCategorizationService>(Groq);
        });
    }
}
