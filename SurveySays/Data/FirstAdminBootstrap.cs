using Microsoft.AspNetCore.Identity;

namespace SurveySays.Data;

/// <summary>
/// Creates or promotes the first Admin from operator-supplied configuration.
/// Registration stays in the User role; this path is the only production way to get an Admin
/// without the Development demo seed.
/// </summary>
public static class FirstAdminBootstrap
{
    /// <summary>Configuration key for the first Admin email. Environment variable: <c>FirstAdmin__Email</c>.</summary>
    public const string EmailKey = "FirstAdmin:Email";

    /// <summary>Configuration key for the first Admin password. Environment variable: <c>FirstAdmin__Password</c>.</summary>
    public const string PasswordKey = "FirstAdmin:Password";

    /// <summary>
    /// When no Admin exists, creates or promotes the account named by <see cref="EmailKey"/>.
    /// Does nothing when an Admin is already present or when the email is not configured.
    /// </summary>
    /// <param name="services">The current scope, which must include Identity and configuration.</param>
    public static async Task EnsureAsync(IServiceProvider services)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        var existingAdmins = await userManager.GetUsersInRoleAsync("Admin");
        if (existingAdmins.Count > 0)
        {
            return;
        }

        var email = configuration[EmailKey]?.Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            return;
        }

        var user = await userManager.FindByEmailAsync(email);
        if (user != null)
        {
            await AddRoleAsync(userManager, user, "Admin");
            if (!await userManager.IsInRoleAsync(user, "User"))
            {
                await AddRoleAsync(userManager, user, "User");
            }

            return;
        }

        var password = configuration[PasswordKey];
        if (string.IsNullOrEmpty(password))
        {
            throw new InvalidOperationException(
                "No Admin exists and the configured first-admin email is not registered. " +
                "Set FirstAdmin__Password in the host environment to create that account, " +
                "or register the email first and restart with FirstAdmin__Email set.");
        }

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Could not create the first Admin: " +
                string.Join("; ", createResult.Errors.Select(error => error.Description)));
        }

        await AddRoleAsync(userManager, user, "Admin");
        await AddRoleAsync(userManager, user, "User");
    }

    private static async Task AddRoleAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationUser user,
        string role)
    {
        var roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not add the first Admin to {role}: " +
                string.Join("; ", roleResult.Errors.Select(error => error.Description)));
        }
    }
}
