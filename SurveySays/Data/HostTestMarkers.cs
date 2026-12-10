namespace SurveySays.Data;

/// <summary>
/// Process markers used only by the WebApplicationFactory host tests.
/// Production never sets these, so PostgreSQL migrations and JSON seeding stay unchanged.
/// </summary>
public static class HostTestMarkers
{
    /// <summary>Environment variable that opts the seeder into the SQLite host-test path.</summary>
    public const string EnvironmentVariable = "SURVEYSAYS_TESTING";

    /// <summary>Value that enables the host-test path.</summary>
    public const string EnabledValue = "1";
}
