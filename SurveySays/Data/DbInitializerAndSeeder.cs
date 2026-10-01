using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace SurveySays.Data;

public static class DbInitializerAndSeeder
{
    /// <summary>
    /// Deletes the application's current database, creates a new empty database,
    /// and runs the standard seed process to restore the required roles and
    /// administrator account.
    /// </summary>
    /// <remarks>
    /// This operation permanently removes all existing application and Identity
    /// data. It is intended for the protected administration dashboard and should
    /// not be exposed to users who are not administrators.
    /// </remarks>
    /// <param name="services">
    /// The scoped service provider used to retrieve the database context and the
    /// Identity services needed by the normal seed process.
    /// </param>
    /// <returns>A task that represents the asynchronous rebuild operation.</returns>
    public static async Task RecreateAndSeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();

        await context.Database.EnsureDeletedAsync();
        await SeedAsync(services);
    }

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
        // 2. Make sure the Admin and Student role exists.
        // ------------------------------------------------------------
        string[] roles = { "Admin", "User" };

        foreach (string role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(
                    new IdentityRole(role));

                if (!roleResult.Succeeded)
                {
                    throw new Exception(
                        $"Could not create role {role}: " +
                        string.Join("; ",
                            roleResult.Errors.Select(e => e.Description)));
                }
            }
        }

        var seedUsers = new[]
        {
            new { Email = "admin@surveysays.org", Role = "Admin" },
            new { Email = "jim@surveysays.org", Role = "User" },
            new { Email = "jess@surveysays.org", Role = "User" },
            new { Email = "rando@rando.com", Role = (string?)null! }
        };

        const string seedPassword = "xyzzy123";

        foreach (var seedUser in seedUsers)
        {
            var user =
                await userManager.FindByEmailAsync(seedUser.Email);

            // Create the user only if they do not already exist.
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = seedUser.Email,
                    Email = seedUser.Email,
                    EmailConfirmed = true
                };

                var userResult =
                    await userManager.CreateAsync(
                        user,
                        seedPassword);

                if (!userResult.Succeeded)
                {
                    throw new Exception(
                        $"Could not create user {seedUser.Email}: " +
                        string.Join("; ",
                            userResult.Errors.Select(
                                error => error.Description)));
                }
            }

            // Assign the role if this user is supposed to have one
            // and does not already have it.
            if (seedUser.Role != null &&
                !await userManager.IsInRoleAsync(
                    user,
                    seedUser.Role))
            {
                var roleResult =
                    await userManager.AddToRoleAsync(
                        user,
                        seedUser.Role);

                if (!roleResult.Succeeded)
                {
                    throw new Exception(
                        $"Could not add {seedUser.Email} " +
                        $"to role {seedUser.Role}: " +
                        string.Join("; ",
                            roleResult.Errors.Select(
                                error => error.Description)));
                }
            }
        }

        await SeedQuestionsAsync(context, userManager);
    }

    private static async Task SeedQuestionsAsync(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        // IF database has questions, don't do this stuff
        if (await context.Questions.AnyAsync())
        {
            return;
        }

        var admin = await userManager.FindByEmailAsync("admin@surveysays.org");
        var jim = await userManager.FindByEmailAsync("jim@surveysays.org");
        var jess = await userManager.FindByEmailAsync("jess@surveysays.org");

        if (admin == null || jim == null || jess == null)
        {
            return;
        }

        var now = DateTime.UtcNow;

        var questions = new List<Question>
        {
            new Question
            {
                Prompt = "What is your favorite color?",
                Type = QuestionType.FreeForm,
                Status = QuestionStatus.Approved,
                AuthorId = jim.Id,
                ReviewerId = admin.Id,
                ReviewedAtUtc = now.AddDays(-2),
                CreatedAtUtc = now.AddDays(-5),
                UpdatedAtUtc = now.AddDays(-5)
            },

            new Question
            {
                Prompt = "What is your favorite fruit?",
                Type = QuestionType.FreeForm,
                Status = QuestionStatus.PendingApproval,
                AuthorId = jim.Id,
                CreatedAtUtc = now.AddDays(-1),
                UpdatedAtUtc = now.AddDays(-1)
            },

            new Question
            {
                Prompt = "What color is my underwear?",
                Type = QuestionType.FreeForm,
                Status = QuestionStatus.Rejected,
                RejectionReason = RejectionReason.Inappropriate,
                RejectionNote = "This question is not appropriate for a survey.",
                AuthorId = jim.Id,
                ReviewerId = admin.Id,
                ReviewedAtUtc = now.AddDays(-1),
                CreatedAtUtc = now.AddDays(-3),
                UpdatedAtUtc = now.AddDays(-1)
            },

            new Question
            {
                Prompt = "What is your height in centimeters?",
                Type = QuestionType.FreeForm,
                Status = QuestionStatus.Approved,
                AuthorId = jess.Id,
                ReviewerId = admin.Id,
                ReviewedAtUtc = now.AddDays(-3),
                CreatedAtUtc = now.AddDays(-6),
                UpdatedAtUtc = now.AddDays(-6)
            },

            new Question
            {
                Prompt = "What is your favorite programming language?",
                Type = QuestionType.FreeForm,
                Status = QuestionStatus.Draft,
                AuthorId = jess.Id,
                CreatedAtUtc = now.AddDays(-1),
                UpdatedAtUtc = now.AddDays(-1)
            },

            new Question
            {
                Prompt = "What is your favorite animal?",
                Type = QuestionType.FreeForm,
                Status = QuestionStatus.PendingApproval,
                AuthorId = jess.Id,
                CreatedAtUtc = now.AddDays(-2),
                UpdatedAtUtc = now.AddDays(-2)
            }
        };

        await context.Questions.AddRangeAsync(questions);
        await context.SaveChangesAsync();
    }
}