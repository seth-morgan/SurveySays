using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SurveySays.Models.DbModels;

namespace SurveySays.Data;

public static class DbInitializerAndSeeder
{
    public static async Task RecreateAndSeedAsync(IServiceProvider services)
    {
        // Recreating the database wipes live data, so this path stays on development hosts.
        RefuseUnlessDevelopment(services, "Database recreate");

        var context = services.GetRequiredService<ApplicationDbContext>();

        await context.Database.EnsureDeletedAsync();
        await SeedAsync(services);
    }

    /// <summary>
    /// Throws when demo user seeding or database recreate is requested outside Development.
    /// </summary>
    /// <param name="services">The current scope, which must include the host environment.</param>
    /// <param name="action">The refused action name, used in the exception message.</param>
    public static void RefuseUnlessDevelopment(IServiceProvider services, string action)
    {
        var environment = services.GetRequiredService<IHostEnvironment>();
        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                $"{action} is allowed only when the environment is Development.");
        }
    }

    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        // Host tests set SURVEYSAYS_TESTING=1 and replace the DbContext with an in-memory SQLite
        // database. That path must never run against PostgreSQL, so the main app database is untouched.
        var isTesting = string.Equals(
            Environment.GetEnvironmentVariable(HostTestMarkers.EnvironmentVariable),
            HostTestMarkers.EnabledValue,
            StringComparison.Ordinal);

        if (isTesting)
        {
            if (context.Database.IsNpgsql())
            {
                throw new InvalidOperationException(
                    $"{HostTestMarkers.EnvironmentVariable} is set, but the database provider is PostgreSQL. " +
                    "Host tests must use SQLite so the main database is never migrated, seeded, or modified.");
            }

            await context.Database.EnsureCreatedAsync();
        }
        else
        {
            await context.Database.MigrateAsync();
        }

        string[] roles = { "Admin", "User" };
        foreach (string role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
                if (!roleResult.Succeeded)
                {
                    throw new Exception($"Could not create role {role}: " +
                        string.Join("; ", roleResult.Errors.Select(e => e.Description)));
                }
            }
        }

        // First Admin comes from operator configuration, never from a checked-in production password.
        await FirstAdminBootstrap.EnsureAsync(services);

        // Host tests create their own Admin and User accounts after the host starts.
        // Skipping StartupSeeding.json keeps the real database and demo seed out of the test host.
        if (isTesting)
        {
            return;
        }

        // Demo users share a checked-in development password. A public host must not create those accounts.
        var environment = services.GetRequiredService<IHostEnvironment>();
        if (!environment.IsDevelopment())
        {
            return;
        }

        RefuseUnlessDevelopment(services, "Demo user seeding");

        // Locate StartupSeeding.json reliably across local dev and Linux EC2
        string jsonPath = Path.Combine(AppContext.BaseDirectory, "Data", "StartupSeeding.json");

        // Fallback for development if not yet copied to bin/
        if (!File.Exists(jsonPath))
        {
            jsonPath = Path.Combine(Directory.GetCurrentDirectory(), "Data", "StartupSeeding.json");
        }

        if (!File.Exists(jsonPath))
        {
            throw new FileNotFoundException($"Seed file not found at: {jsonPath}. Make sure it is in Data/StartupSeeding.json and set to CopyToOutputDirectory.");
        }

        string jsonString = await File.ReadAllTextAsync(jsonPath);
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var seedData = JsonSerializer.Deserialize<StartupSeedData>(jsonString, options)
            ?? throw new InvalidOperationException("Failed to deserialize StartupSeeding.json.");

        // Seed Users
        const string defaultPassword = "xyzzy123";
        var userMapByEmail = new Dictionary<string, ApplicationUser>(StringComparer.OrdinalIgnoreCase);

        foreach (var userDto in seedData.Users)
        {
            var user = await userManager.FindByEmailAsync(userDto.Email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = userDto.Email,
                    Email = userDto.Email,
                    EmailConfirmed = true
                };

                var userResult = await userManager.CreateAsync(user, defaultPassword);
                if (!userResult.Succeeded)
                {
                    throw new Exception($"Could not create user {userDto.Email}: " +
                        string.Join("; ", userResult.Errors.Select(e => e.Description)));
                }
            }

            // Normalize role string
            string normalizedRole = userDto.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) ? "Admin" : "User";

            if (!await userManager.IsInRoleAsync(user, normalizedRole))
            {
                await userManager.AddToRoleAsync(user, normalizedRole);
            }

            userMapByEmail[user.Email!] = user;
        }

        // Seed Questions
        var questionMapById = new Dictionary<int, Question>();

        if (!await context.Questions.AnyAsync() && seedData.Questions.Count > 0)
        {
            var defaultAdmin = userMapByEmail["admin@surveysays.org"];
            var now = DateTime.UtcNow;

            var questionsToInsert = new List<Question>();

            foreach (var qDto in seedData.Questions)
            {
                var status = Enum.TryParse<QuestionStatus>(qDto.Status, true, out var parsedStatus)
                    ? parsedStatus
                    : QuestionStatus.Approved;

                var author = userMapByEmail.TryGetValue(qDto.AuthorEmail, out var foundAuthor)
                    ? foundAuthor
                    : defaultAdmin;

                var question = new Question
                {
                    Id = qDto.Id,
                    Prompt = qDto.Prompt,
                    Type = QuestionType.FreeForm,
                    Status = status,
                    AuthorId = author.Id,
                    ReviewerId = status == QuestionStatus.Approved ? defaultAdmin.Id : null,
                    ReviewedAtUtc = status == QuestionStatus.Approved ? now.AddDays(-2) : null,
                    CreatedAtUtc = now.AddDays(-5),
                    UpdatedAtUtc = now.AddDays(-1)
                };

                questionsToInsert.Add(question);
                questionMapById[question.Id] = question;
            }

            await context.Questions.AddRangeAsync(questionsToInsert);
            await context.SaveChangesAsync();
        }

        // Seed Responses
        if (!await context.Responses.AnyAsync() && seedData.Responses.Count > 0)
        {
            var responsesToInsert = new List<Response>();

            foreach (var rDto in seedData.Responses)
            {
                // Ensure respondent and question exist
                if (!userMapByEmail.TryGetValue(rDto.RespondentEmail, out var respondent))
                {
                    continue; // Skip if user not found
                }

                responsesToInsert.Add(new Response
                {
                    QuestionId = rDto.QuestionId,
                    UserId = respondent.Id,
                    AnswerText = rDto.OriginalText,
                });
            }

            await context.Responses.AddRangeAsync(responsesToInsert);
            await context.SaveChangesAsync();
        }
    }
}

// RECORDS DEFINED FOR PARSING
public record StartupSeedData(
    bool IsAnonymized,
    List<SeedUserDto> Users,
    List<SeedQuestionDto> Questions,
    List<SeedResponseDto> Responses
);

public record SeedUserDto(
    string Email,
    string Role
);

public record SeedQuestionDto(
    int Id,
    string Prompt,
    string AuthorEmail,
    string Status
);

public record SeedResponseDto(
    int QuestionId,
    string RespondentEmail,
    string OriginalText
);