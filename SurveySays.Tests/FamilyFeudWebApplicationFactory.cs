using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SurveySays.Data;

namespace SurveySays.Tests;

/// <summary>
/// Hosts the web app against an in-memory SQLite database and seeds Admin and User accounts.
/// The production PostgreSQL connection string is never used.
/// </summary>
public class FamilyFeudWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    /// <summary>
    /// Host environment used by this factory. Production launch tests override it.
    /// </summary>
    protected virtual string EnvironmentName => "Development";

    public string AdminUserId { get; private set; } = string.Empty;

    public string PlayerUserId { get; private set; } = string.Empty;

    public string OtherUserId { get; private set; } = string.Empty;

    public const string AdminEmail = "admin@familyfeud.test";

    public const string PlayerEmail = "player@familyfeud.test";

    public const string OtherEmail = "other@familyfeud.test";

    public const string Password = "TestPass123";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Environment.SetEnvironmentVariable(
            HostTestMarkers.EnvironmentVariable,
            HostTestMarkers.EnabledValue);

        builder.UseEnvironment(EnvironmentName);
        builder.UseSetting("Authentication:Google:ClientId", "test-client-id");
        builder.UseSetting("Authentication:Google:ClientSecret", "test-client-secret");
        builder.UseSetting("Groq:ApiKey", "test-groq-key");
        // Keep the host off the real connection string even if configuration still contains one.
        builder.UseSetting("ConnectionStrings:DefaultConnection", "DataSource=:memory:");

        builder.ConfigureServices(services =>
        {
            connection.Open();

            // EF Core keeps the first provider unless every options registration is removed.
            services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<ApplicationDbContext>));
            services.RemoveAll(typeof(ApplicationDbContext));

            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseSqlite(connection);
            });

            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                    TestAuthHandler.SchemeName,
                    _ => { });

            services.PostConfigureAll<AuthenticationOptions>(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                options.DefaultForbidScheme = TestAuthHandler.SchemeName;
                options.DefaultScheme = TestAuthHandler.SchemeName;
            });
        });
    }

    /// <summary>
    /// Creates the three test users after the host has ensured the Admin and User roles.
    /// </summary>
    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        AdminUserId = await EnsureUserAsync(userManager, AdminEmail, "Admin", "User");
        PlayerUserId = await EnsureUserAsync(userManager, PlayerEmail, "User");
        OtherUserId = await EnsureUserAsync(userManager, OtherEmail, "User");
    }

    /// <summary>
    /// Returns a client that is either anonymous or signed in as the given user and roles.
    /// </summary>
    public HttpClient CreateAuthenticatedClient(
        string? userId = null,
        string? userName = null,
        params string[] roles)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        if (userId != null)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, userId);
            client.DefaultRequestHeaders.Add(TestAuthHandler.UserNameHeader, userName ?? userId);
            if (roles.Length > 0)
            {
                client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, string.Join(',', roles));
            }
        }

        return client;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            connection.Dispose();
            // Leave SURVEYSAYS_TESTING set. Host tests share this process, and clearing the
            // flag while another factory is starting makes SeedAsync run PostgreSQL migrations.
        }

        base.Dispose(disposing);
    }

    private static async Task<string> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        params string[] roles)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user, Password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not create {email}: {string.Join("; ", createResult.Errors.Select(error => error.Description))}");
            }
        }

        foreach (var role in roles)
        {
            if (!await userManager.IsInRoleAsync(user, role))
            {
                var roleResult = await userManager.AddToRoleAsync(user, role);
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not add {email} to {role}: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
                }
            }
        }

        return user.Id;
    }
}
