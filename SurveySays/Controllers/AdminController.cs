using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SurveySays.Data;
using SurveySays.Models.DbModels;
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
    private readonly IHostEnvironment hostEnvironment;

    /// <summary>
    /// Creates the controller with the Identity user manager used to read users
    /// and the scoped service provider used by the shared database seed code.
    /// </summary>
    /// <param name="dbContext">The application database context.</param>
    /// <param name="userManager">The Identity manager used to read users and their roles.</param>
    /// <param name="services">The current request's scoped service provider.</param>
    /// <param name="hostEnvironment">The host environment used to keep destructive actions off public hosts.</param>
    public AdminController(
        ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager,
        IServiceProvider services, IHostEnvironment hostEnvironment)
    {
        this.dbContext = dbContext;
        this.userManager = userManager;
        this.services = services;
        this.hostEnvironment = hostEnvironment;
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
        [FromServices] IMemoryCache cache,
        CancellationToken cancellationToken)
    {
        var question = await dbContext.Questions
            .FirstOrDefaultAsync(q => q.Id == questionId && q.Status == QuestionStatus.Approved);

        if (question == null)
        {
            return NotFound();
        }

        var existingCategories = await dbContext.CanonicalCategories
            .Where(c => c.QuestionId == questionId)
            .Select(c => c.Name)
            .ToListAsync();

        var uncategorizedResponses = await dbContext.Responses
            .Where(r => r.QuestionId == questionId &&
                        !dbContext.ResponseCategoryAssignments.Any(a => a.ResponseId == r.Id))
            .OrderBy(r => r.Id)
            .ToDictionaryAsync(r => r.Id, r => r.AnswerText);

        if (uncategorizedResponses.Count == 0)
        {
            TempData["InfoMessage"] = "No pending responses to categorize.";
            return RedirectToAction(nameof(Categorization));
        }

        try
        {
            var result = await groqService.GenerateCategoriesAsync(
                question.Prompt,
                existingCategories,
                uncategorizedResponses,
                adminInstructions,
                cancellationToken);

            var proposalId = Guid.NewGuid();
            var proposal = new CachedCategorizationProposal
            {
                ProposalId = proposalId,
                QuestionId = question.Id,
                QuestionPrompt = question.Prompt,
                Categories = result.Categories,
                UnassignedResponseIds = result.UnassignedResponseIds,
                RawJsonResponse = result.RawJson
            };

            var cacheKey = $"categorization:{proposalId}";
            cache.Set(cacheKey, proposal, TimeSpan.FromMinutes(20));

            return RedirectToAction(nameof(Approve), new { proposalId });
        }
        catch (GroqApiException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            TempData["GroqErrorRawOutput"] = ex.RawResponse;
            return RedirectToAction(nameof(Categorize), new { questionId });
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Categorization failed: {ex.Message}";
            return RedirectToAction(nameof(Categorize), new { questionId });
        }
    }

    // Categorization approval workflow: Approve, ConfirmApproval, Reject

    [HttpGet]
    public async Task<IActionResult> Approve(Guid proposalId, [FromServices] IMemoryCache cache)
    {
        var cacheKey = $"categorization:{proposalId}";
        if (!cache.TryGetValue(cacheKey, out CachedCategorizationProposal? proposal) || proposal == null)
        {
            TempData["ErrorMessage"] = "The categorization proposal has expired or does not exist. Please run categorization again.";
            return RedirectToAction(nameof(Categorization));
        }

        // Pull all response IDs across categories to look up their original text in one batch query
        var allResponseIds = proposal.Categories
            .SelectMany(c => c.AssignedResponseIds)
            .Concat(proposal.UnassignedResponseIds)
            .Distinct()
            .ToList();

        var responsesDict = await dbContext.Responses
            .Where(r => allResponseIds.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, r => r.AnswerText);

        var viewModel = new ApproveCategorizationViewModel
        {
            ProposalId = proposal.ProposalId,
            QuestionId = proposal.QuestionId,
            QuestionPrompt = proposal.QuestionPrompt,
            RawJsonResponse = proposal.RawJsonResponse,
            UnassignedResponseCount = proposal.UnassignedResponseIds.Count,
            UnassignedResponses = proposal.UnassignedResponseIds
                .Where(id => responsesDict.ContainsKey(id))
                .Select(id => new AssignedResponseDisplayDto
                {
                    ResponseId = id,
                    AnswerText = responsesDict[id]
                })
                .ToList(),
            Categories = proposal.Categories.Select(c => new ProposedCategoryDisplayDto
            {
                CategoryName = c.CategoryName,
                IsNew = c.IsNew,
                Responses = c.AssignedResponseIds
                    .Where(id => responsesDict.ContainsKey(id))
                    .Select(id => new AssignedResponseDisplayDto
                    {
                        ResponseId = id,
                        AnswerText = responsesDict[id]
                    })
                    .ToList()
            }).ToList()
        };

        return View("Approve", viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmApproval(Guid proposalId, [FromServices] IMemoryCache cache)
    {
        var cacheKey = $"categorization:{proposalId}";
        if (!cache.TryGetValue(cacheKey, out CachedCategorizationProposal? proposal) || proposal == null)
        {
            TempData["ErrorMessage"] = "Proposal expired before approval. Please run categorization again.";
            return RedirectToAction(nameof(Categorization));
        }

        var now = DateTime.UtcNow;

        var existingCategories = await dbContext.CanonicalCategories
            .Where(c => c.QuestionId == proposal.QuestionId)
            .ToDictionaryAsync(c => c.Name.Trim().ToLowerInvariant(), c => c);

        foreach (var catProposal in proposal.Categories)
        {
            var normalizedName = catProposal.CategoryName.Trim().ToLowerInvariant();
            if (!existingCategories.TryGetValue(normalizedName, out _))
            {
                var newCategory = new CanonicalCategory
                {
                    QuestionId = proposal.QuestionId,
                    Name = catProposal.CategoryName.Trim(),
                };
                dbContext.CanonicalCategories.Add(newCategory);
                existingCategories[normalizedName] = newCategory;
            }
        }

        await dbContext.SaveChangesAsync();

        var responseIdsToAssign = proposal.Categories
            .SelectMany(c => c.AssignedResponseIds)
            .Distinct()
            .ToList();

        var alreadyAssignedIds = await dbContext.ResponseCategoryAssignments
            .Where(a => responseIdsToAssign.Contains(a.ResponseId))
            .Select(a => a.ResponseId)
            .ToHashSetAsync();

        var newAssignments = new List<ResponseCategoryAssignment>();

        foreach (var catProposal in proposal.Categories)
        {
            var categoryRecord = existingCategories[catProposal.CategoryName.Trim().ToLowerInvariant()];

            foreach (var respId in catProposal.AssignedResponseIds)
            {
                if (!alreadyAssignedIds.Contains(respId))
                {
                    newAssignments.Add(new ResponseCategoryAssignment
                    {
                        ResponseId = respId,
                        CanonicalCategoryId = categoryRecord.Id,
                    });
                    alreadyAssignedIds.Add(respId);
                }
            }
        }

        if (newAssignments.Count > 0)
        {
            await dbContext.ResponseCategoryAssignments.AddRangeAsync(newAssignments);
            await dbContext.SaveChangesAsync();
        }

        cache.Remove(cacheKey);

        var leftoverCount = proposal.UnassignedResponseIds.Count;
        TempData["SuccessMessage"] = leftoverCount == 0
            ? $"Successfully approved and persisted {newAssignments.Count} response category assignments."
            : $"Successfully approved and persisted {newAssignments.Count} response category assignments. {leftoverCount} pending responses were left unassigned.";
        return RedirectToAction(nameof(Categorization));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Reject(Guid proposalId, [FromServices] IMemoryCache cache)
    {
        var cacheKey = $"categorization:{proposalId}";
        cache.Remove(cacheKey);

        TempData["InfoMessage"] = "Categorization proposal discarded without altering the database.";
        return RedirectToAction(nameof(Categorization));
    }

    // Manual reset and add category endpoints

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddManualCategory(int questionId, string categoryName)
    {
        if (string.IsNullOrWhiteSpace(categoryName))
        {
            TempData["ErrorMessage"] = "Category name cannot be blank.";
            return RedirectToAction(nameof(Categorize), new { questionId });
        }

        var cleanName = categoryName.Trim();

        bool exists = await dbContext.CanonicalCategories
            .AnyAsync(c => c.QuestionId == questionId && 
                        c.Name.ToLower() == cleanName.ToLower());

        if (exists)
        {
            TempData["ErrorMessage"] = $"Category '{cleanName}' already exists for this question.";
            return RedirectToAction(nameof(Categorize), new { questionId });
        }

        var newCategory = new CanonicalCategory
        {
            QuestionId = questionId,
            Name = cleanName,
        };

        dbContext.CanonicalCategories.Add(newCategory);
        await dbContext.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Added category '{cleanName}'.";
        return RedirectToAction(nameof(Categorize), new { questionId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetQuestionCategories(int questionId)
    {
        var questionResponseIds = await dbContext.Responses
            .Where(r => r.QuestionId == questionId)
            .Select(r => r.Id)
            .ToListAsync();

        var assignmentsToRemove = await dbContext.ResponseCategoryAssignments
            .Where(a => questionResponseIds.Contains(a.ResponseId))
            .ToListAsync();

        if (assignmentsToRemove.Count > 0)
        {
            dbContext.ResponseCategoryAssignments.RemoveRange(assignmentsToRemove);
        }

        var categoriesToRemove = await dbContext.CanonicalCategories
            .Where(c => c.QuestionId == questionId)
            .ToListAsync();

        if (categoriesToRemove.Count > 0)
        {
            dbContext.CanonicalCategories.RemoveRange(categoriesToRemove);
        }

        await dbContext.SaveChangesAsync();

        TempData["InfoMessage"] = $"Reset complete: cleared {assignmentsToRemove.Count} response assignments and {categoriesToRemove.Count} canonical categories.";
        return RedirectToAction(nameof(Categorize), new { questionId });
    }

    // Ordering Game Methods

    // GET: /Admin/OrderingGame
    public async Task<IActionResult> OrderingGame()
    {
        // Load currently active question + its live stats (if one exists)
        var activeQuestion = await dbContext.Questions
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.IsOrderingGameActive);

        ActiveGameStatsViewModel? activeStats = null;
        if (activeQuestion != null)
        {
            var attempts = await dbContext.OrderingGameAttempts
                .AsNoTracking()
                .Where(a => a.QuestionId == activeQuestion.Id)
                .ToListAsync();

            activeStats = new ActiveGameStatsViewModel
            {
                QuestionId = activeQuestion.Id,
                QuestionText = activeQuestion.Prompt,
                AttemptCount = attempts.Count,
                AverageScore = attempts.Count > 0 ? attempts.Average(a => a.Score) : 0.0,
                TopFiveCategories = await GetTopFiveCategoriesAsync(activeQuestion.Id)
            };
        }

        // Load approved, unused, non-active questions (adjust q.IsApproved to match your Question model)
        var candidateQuestions = await dbContext.Questions
            .AsNoTracking()
            .Where(q => q.Status == QuestionStatus.Approved && !q.IsOrderingGameActive)
            .OrderBy(q => q.Prompt)
            .ToListAsync();

        var eligibleOptions = new List<EligibleQuestionOptionViewModel>();
        foreach (var q in candidateQuestions)
        {
            var topFive = await GetTopFiveCategoriesAsync(q.Id);
            if (topFive.Count >= 5)
            {
                eligibleOptions.Add(new EligibleQuestionOptionViewModel
                {
                    QuestionId = q.Id,
                    QuestionText = q.Prompt,
                    DistinctCategoryCount = topFive.Count,
                    TopFivePreview = topFive
                });
            }
        }

        return View(new AdminOrderingGameViewModel
        {
            ActiveGame = activeStats,
            EligibleQuestions = eligibleOptions
        });
    }

    // POST: /Admin/ActivateOrderingGame
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivateOrderingGame(int questionId)
    {
        var target = await dbContext.Questions.FirstOrDefaultAsync(q => q.Id == questionId);
        if (target == null || target.Status != QuestionStatus.Approved)
        {
            TempData["Error"] = "Selected question is invalid or not approved.";
            return RedirectToAction(nameof(OrderingGame));
        }

        var topFive = await GetTopFiveCategoriesAsync(questionId);
        if (topFive.Count < 5)
        {
            TempData["Error"] = "Question must have at least 5 distinct categorized responses.";
            return RedirectToAction(nameof(OrderingGame));
        }

        // Ensure no other question remains active
        var currentlyActive = await dbContext.Questions.Where(q => q.IsOrderingGameActive).ToListAsync();
        foreach (var q in currentlyActive)
        {
            q.IsOrderingGameActive = false;
        }

        target.IsOrderingGameActive = true;
        await dbContext.SaveChangesAsync();

        TempData["Success"] = "Ordering Game activated!";
        return RedirectToAction(nameof(OrderingGame));
    }

    // POST: /Admin/DeactivateOrderingGame
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateOrderingGame(int questionId)
    {
        var target = await dbContext.Questions.FirstOrDefaultAsync(q => q.Id == questionId);
        if (target != null)
        {
            target.IsOrderingGameActive = false;
            await dbContext.SaveChangesAsync();
            TempData["Success"] = "Ordering Game deactivated.";
        }

        return RedirectToAction(nameof(OrderingGame));
    }

    private async Task<List<CategoryCountDto>> GetTopFiveCategoriesAsync(int questionId)
    {
        return await dbContext.ResponseCategoryAssignments
            .Where(rca => rca.Response.QuestionId == questionId)
            .GroupBy(rca => new
            {
                rca.CanonicalCategoryId,
                rca.CanonicalCategory.Name
            })
            .Select(g => new CategoryCountDto
            {
                CategoryId = g.Key.CanonicalCategoryId,
                CategoryName = g.Key.Name,
                ResponseCount = g.Count()
            })
            .OrderByDescending(c => c.ResponseCount)
            .ThenBy(c => c.CategoryId)
            .Take(5)
            .ToListAsync();
    }

    /// <summary>
    /// Permanently deletes the current database, recreates its schema, and runs
    /// the standard seed routine to restore the application's initial data.
    /// Available only in Development.
    /// </summary>
    /// <returns>A redirect to the refreshed database dashboard, or not found outside Development.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecreateDatabase()
    {
        // Recreating the database wipes live data, so the action stays on development hosts.
        if (!hostEnvironment.IsDevelopment())
        {
            return NotFound();
        }

        await DbInitializerAndSeeder.RecreateAndSeedAsync(services);

        TempData["StatusMessage"] = "The database was recreated and reseeded successfully.";
        return RedirectToAction(nameof(DatabaseDashboard));
    }
}
