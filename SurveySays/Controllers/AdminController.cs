using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SurveySays.Data;
using SurveySays.Models.ViewModels;

namespace SurveySays.Controllers;

/// <summary>
/// Provides database administration tools that are restricted to members of
/// the <c>admin</c> role.
/// </summary>
[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> userManager;
    private readonly IServiceProvider services;
    private readonly ApplicationDbContext dbContext;

    /// <summary>
    /// Creates the controller with the Identity user manager used to read users
    /// and the scoped service provider used by the shared database seed code.
    /// </summary>
    /// <param name="userManager">The Identity manager used to read users and their roles.</param>
    /// <param name="services">The current request's scoped service provider.</param>
    public AdminController(
        ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager,
        IServiceProvider services)
    {
        this.dbContext = dbContext;
        this.userManager = userManager;
        this.services = services;
    }

    /// <summary>
    /// Displays the database dashboard with every current user's name and role
    /// assignments.
    /// </summary>
    /// <returns>The database dashboard view populated with current Identity data.</returns>
    [HttpGet]
    public async Task<IActionResult> DatabaseDashboard()
    {
        var users = await userManager.Users
            .OrderBy(user => user.UserName)
            .ToListAsync();

        var displayedUsers = new List<UserRoleViewModel>();

        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);

            displayedUsers.Add(new UserRoleViewModel
            {
                UserName = user.UserName ?? user.Email ?? "Unknown user",
                Roles = roles.OrderBy(role => role).ToList()
            });
        }

        return View(new AdminDashboardViewModel
        {
            Users = displayedUsers
        });
    }

    [HttpGet]
    public async Task<IActionResult> Questions()
    {
        var questions = await dbContext.Questions
            .Include(q => q.Author)
            .OrderByDescending(q => q.UpdatedAtUtc)
            .ToListAsync();

        return View(questions);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveQuestion(int id)
    {
        var adminId = userManager.GetUserId(User);
        var question = await dbContext.Questions.FindAsync(id);

        if (question is not null && question.Status == QuestionStatus.PendingApproval)
        {
            question.Status = QuestionStatus.Approved;
            question.ReviewerId = adminId;
            question.ReviewedAtUtc = DateTime.UtcNow;
            question.UpdatedAtUtc = DateTime.UtcNow;

            await dbContext.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Questions));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectQuestion(int id, RejectionReason reason, string? note)
    {
        var adminId = userManager.GetUserId(User);
        var question = await dbContext.Questions.FindAsync(id);

        if (question is not null && question.Status == QuestionStatus.PendingApproval)
        {
            question.Status = QuestionStatus.Rejected;
            question.ReviewerId = adminId;
            question.ReviewedAtUtc = DateTime.UtcNow;
            question.RejectionReason = reason;
            question.RejectionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            question.UpdatedAtUtc = DateTime.UtcNow;

            await dbContext.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Questions));
    }

    [HttpGet]
    public async Task<IActionResult> Categorization()
    {
        var questionsData = await dbContext.Questions
            .Where(q => q.Status == QuestionStatus.Approved)
            .OrderBy(q => q.Id)
            .Select(q => new QuestionCategorizationMetricsViewModel
            {
                QuestionId = q.Id,
                Prompt = q.Prompt,
                TotalResponsesCount = dbContext.Responses
                    .Count(r => r.QuestionId == q.Id),
                CanonicalCategoriesCount = dbContext.CanonicalCategories
                    .Count(c => c.QuestionId == q.Id),
                CategorizedResponsesCount = dbContext.Responses
                    .Count(r => r.QuestionId == q.Id && 
                                dbContext.ResponseCategoryAssignments.Any(a => a.ResponseId == r.Id))
            })
            .ToListAsync();

        var viewModel = new CategorizationDashboardViewModel
        {
            Questions = questionsData
        };

        return View("Categorization", viewModel);
    }

    /// <summary>
    /// Permanently deletes the current database, recreates its schema, and runs
    /// the standard seed routine to restore the application's initial data.
    /// </summary>
    /// <returns>A redirect to the refreshed database dashboard.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecreateDatabase()
    {
        await DbInitializerAndSeeder.RecreateAndSeedAsync(services);

        TempData["StatusMessage"] = "The database was recreated and reseeded successfully.";
        return RedirectToAction(nameof(DatabaseDashboard));
    }
}
