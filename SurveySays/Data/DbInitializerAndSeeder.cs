using Microsoft.AspNetCore.Identity;

namespace SurveySays.Data;

public static class DbInitializerAndSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        // Get the objects we need from ASP.NET Core's dependency injection system.
        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        // ------------------------------------------------------------
        // 1. Make sure the database exists.
        //
        // EnsureCreated() creates the database and its tables if they
        // don't already exist. It does NOT use EF Core migrations.
        // ------------------------------------------------------------
        await context.Database.EnsureCreatedAsync();

        // ------------------------------------------------------------
        // 2. Make sure the Admin role exists.
        // ------------------------------------------------------------
        const string adminRole = "Admin";

        if (!await roleManager.RoleExistsAsync(adminRole))
        {
            var roleResult = await roleManager.CreateAsync(
                new IdentityRole(adminRole));

            if (!roleResult.Succeeded)
            {
                throw new Exception(
                    "Could not create Admin role: " +
                    string.Join("; ",
                        roleResult.Errors.Select(e => e.Description)));
            }
        }

        // ------------------------------------------------------------
        // 3. Make sure the default admin user exists.
        // ------------------------------------------------------------
        const string adminEmail = "admin@surveysays.org";
        const string adminPassword = "xyzzy123";

        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,

                // Normally CreateAsync(user, password) would check the
                // configured Identity password rules.
                //
                // We deliberately hash this known seed password ourselves
                // so this particular account does not have to satisfy
                // the normal password policy.
                PasswordHash = userManager.PasswordHasher.HashPassword(
                    adminUser,
                    adminPassword)
            };

            // This overload creates the user without running the
            // password validator. The password is already hashed above.
            var userResult = await userManager.CreateAsync(adminUser);

            if (!userResult.Succeeded)
            {
                throw new Exception(
                    "Could not create admin user: " +
                    string.Join("; ",
                        userResult.Errors.Select(e => e.Description)));
            }
        }

        // ------------------------------------------------------------
        // 4. Make sure the admin user belongs to the Admin role.
        // ------------------------------------------------------------
        if (!await userManager.IsInRoleAsync(adminUser, adminRole))
        {
            var roleResult = await userManager.AddToRoleAsync(
                adminUser,
                adminRole);

            if (!roleResult.Succeeded)
            {
                throw new Exception(
                    "Could not add admin user to Admin role: " +
                    string.Join("; ",
                        roleResult.Errors.Select(e => e.Description)));
            }
        }
    }
}
