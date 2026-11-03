using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SurveySays.Data;
using SurveySays.Models.ViewModels;
using SurveySays.Services;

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

    [HttpGet]
    public async Task<IActionResult> Categorize(int questionId)
    {
        // Fetch approved question
        var question = await dbContext.Questions
            .FirstOrDefaultAsync(q => q.Id == questionId && q.Status == QuestionStatus.Approved);

        if (question == null)
        {
            return NotFound();
        }

        // Fetch existing canonical categories for this question
        var existingCategories = await dbContext.CanonicalCategories
            .Where(c => c.QuestionId == questionId)
            .OrderBy(c => c.Name)
            .Select(c => c.Name)
            .ToListAsync();

        // Query responses that do not have an entry in ResponseCategoryAssignments
        var uncategorized = await dbContext.Responses
            .Where(r => r.QuestionId == questionId &&
                        !dbContext.ResponseCategoryAssignments.Any(a => a.ResponseId == r.Id))
            .OrderBy(r => r.Id)
            .Select(r => new UncategorizedAnswerDto
            {
                ResponseId = r.Id,
                AnswerText = r.AnswerText
            })
            .ToListAsync();

        if (!uncategorized.Any())
        {
            TempData["InfoMessage"] = "All responses for this question are already categorized.";
            return RedirectToAction(nameof(Categorization));
        }

        var viewModel = new CategorizeQuestionViewModel
        {
            QuestionId = question.Id,
            Prompt = question.Prompt,
            ExistingCategories = existingCategories,
            UncategorizedResponses = uncategorized
        };

        return View("Categorize", viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExecuteCategorization(int questionId, string? adminInstructions, 
        [FromServices] IGroqCategorizationService groqService,
        [FromServices] IMemoryCache cache)
    {
        var question = await dbContext.Questions
            .FirstOrDefaultAsync(q => q.Id == questionId && q.Status == QuestionStatus.Approved);

        if (question == null)
        {
            return NotFound();
        }

        // Existing categories
        var existingCategories = await dbContext.CanonicalCategories
            .Where(c => c.QuestionId == questionId)
            .Select(c => c.Name)
            .ToListAsync();

        // Unassigned responses
        var uncategorizedResponses = await dbContext.Responses
            .Where(r => r.QuestionId == questionId &&
                        !dbContext.ResponseCategoryAssignments.Any(a => a.ResponseId == r.Id))
            .ToDictionaryAsync(r => r.Id, r => r.AnswerText);

        if (uncategorizedResponses.Count == 0)
        {
            TempData["InfoMessage"] = "No pending responses to categorize.";
            return RedirectToAction(nameof(Categorization));
        }

        try
        {
            // 1. Call Groq API
            var result = await groqService.GenerateCategoriesAsync(
                question.Prompt,
                existingCategories,
                uncategorizedResponses,
                adminInstructions);

            // 2. Wrap into a proposal
            var proposalId = Guid.NewGuid();
            var proposal = new CachedCategorizationProposal
            {
                ProposalId = proposalId,
                QuestionId = question.Id,
                QuestionPrompt = question.Prompt,
                Categories = result.Categories
            };

            // 3. Cache proposal for 20 minutes
            var cacheKey = $"categorization:{proposalId}";
            cache.Set(cacheKey, proposal, TimeSpan.FromMinutes(20));

            // 4. Redirect to Review/Approve screen
            return RedirectToAction(nameof(Approve), new { proposalId });
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Categorization failed: {ex.Message}";
            return RedirectToAction(nameof(Categorize), new { questionId });
        }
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
