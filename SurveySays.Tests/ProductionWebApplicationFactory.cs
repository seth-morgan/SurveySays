namespace SurveySays.Tests;

/// <summary>
/// Hosts the web app as Production so launch tests can check public-host behavior.
/// </summary>
public sealed class ProductionWebApplicationFactory : FamilyFeudWebApplicationFactory
{
    /// <inheritdoc />
    protected override string EnvironmentName => "Production";
}
