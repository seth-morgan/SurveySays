using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SurveySays.Data;
using SurveySays.Models.DbModels;
using SurveySays.Models.ViewModels;

namespace SurveySays.Controllers;

[Authorize]
public class OrderingGameController : Controller
{
    private readonly ApplicationDbContext dbContext;
    private readonly UserManager<ApplicationUser> userManager;


    public OrderingGameController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        this.dbContext = context;
        this.userManager = userManager;
    }

    // GET: /OrderingGame
    public async Task<IActionResult> Index()
    {
        var currentUserId = userManager.GetUserId(User);
        if (currentUserId == null)
        {
            return Unauthorized();
        }

        // Find the currently active question
        var activeQuestion = await dbContext.Questions
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.IsOrderingGameActive);

        if (activeQuestion == null)
        {
            return View(new OrderingGameViewModel
            {
                State = OrderingGameState.Unavailable
            });
        }

        // Check if this user already submitted an attempt for this question
        var existingAttempt = await dbContext.OrderingGameAttempts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.PlayerId == currentUserId && a.QuestionId == activeQuestion.Id);

        if (existingAttempt != null)
        {
            // Load all referenced category names in one query
            var allIds = existingAttempt.OrderedCategoryIds
                .Concat(existingAttempt.CorrectCategoryIds)
                .Distinct()
                .ToList();

            var categoryLookup = await dbContext.CanonicalCategories
                .Where(c => allIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => c.Name); // Adjust .Name if your property differs

            var rows = new List<ResultRowViewModel>();
            for (int i = 0; i < 5; i++)
            {
                int guessedId = existingAttempt.OrderedCategoryIds[i];
                int actualId = existingAttempt.CorrectCategoryIds[i];

                rows.Add(new ResultRowViewModel
                {
                    Rank = i + 1,
                    GuessedCategoryName = categoryLookup.GetValueOrDefault(guessedId, $"Category #{guessedId}"),
                    ActualCategoryName = categoryLookup.GetValueOrDefault(actualId, $"Category #{actualId}"),
                    IsMatch = guessedId == actualId
                });
            }

            return View(new OrderingGameViewModel
            {
                State = OrderingGameState.Completed,
                QuestionId = activeQuestion.Id,
                QuestionText = activeQuestion.Prompt,
                Score = existingAttempt.Score,
                CompletedAtUtc = existingAttempt.CompletedAtUtc,
                ComparisonRows = rows
            });
        }

        // Otherwise load the top 5 categories and shuffle them for the game board
        var topFive = await GetTopFiveCategoriesAsync(activeQuestion.Id);
        if (topFive.Count < 5)
        {
            return View(new OrderingGameViewModel
            {
                State = OrderingGameState.Unavailable
            });
        }

        var shuffled = topFive
            .OrderBy(_ => Random.Shared.Next())
            .Select(c => new CategoryOptionViewModel
            {
                CategoryId = c.CategoryId,
                CategoryName = c.CategoryName
            })
            .ToList();

        return View(new OrderingGameViewModel
        {
            State = OrderingGameState.Playable,
            QuestionId = activeQuestion.Id,
            QuestionText = activeQuestion.Prompt,
            ShuffledCategories = shuffled
        });
    }

    // POST: /OrderingGame/Submit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(int questionId, int[] orderedCategoryIds)
    {
        var currentUserId = userManager.GetUserId(User);
        if (currentUserId == null)
        {
            return Unauthorized();
        }

        // Verify the submitted question is still the active Ordering Game
        var activeQuestion = await dbContext.Questions
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == questionId && q.IsOrderingGameActive);

        if (activeQuestion == null)
        {
            TempData["Error"] = "That ordering game is no longer active.";
            return RedirectToAction(nameof(Index));
        }

        // Enforce one attempt per user per question
        bool alreadyPlayed = await dbContext.OrderingGameAttempts
            .AnyAsync(a => a.PlayerId == currentUserId && a.QuestionId == questionId);

        if (alreadyPlayed)
        {
            return RedirectToAction(nameof(Index));
        }

        // Recompute the true top 5 categories on the server
        var topFive = await GetTopFiveCategoriesAsync(questionId);
        if (topFive.Count < 5)
        {
            TempData["Error"] = "This question does not have enough categorized responses.";
            return RedirectToAction(nameof(Index));
        }

        int[] correctIds = topFive.Select(c => c.CategoryId).ToArray();

        // Validate the submitted array has 5 unique IDs matching the exact canonical top 5
        if (orderedCategoryIds == null
            || orderedCategoryIds.Length != 5
            || orderedCategoryIds.Distinct().Count() != 5
            || !orderedCategoryIds.All(id => correctIds.Contains(id)))
        {
            TempData["Error"] = "Invalid submission. Please arrange all 5 categories before submitting.";
            return RedirectToAction(nameof(Index));
        }

        // Score positional accuracy (0 to 5)
        int score = 0;
        for (int i = 0; i < 5; i++)
        {
            if (orderedCategoryIds[i] == correctIds[i])
            {
                score++;
            }
        }

        // Save attempt with the historical snapshot of CorrectCategoryIds
        var attempt = new OrderingGameAttempt
        {
            PlayerId = currentUserId,
            QuestionId = questionId,
            OrderedCategoryIds = orderedCategoryIds,
            CorrectCategoryIds = correctIds,
            Score = score,
            CompletedAtUtc = DateTime.UtcNow
        };

        dbContext.OrderingGameAttempts.Add(attempt);
        await dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // GET: /OrderingGame/Leaderboard
    public async Task<IActionResult> Leaderboard()
    {
        var entries = await dbContext.OrderingGameAttempts
            .GroupBy(a => a.PlayerId)
            .Select(g => new
            {
                PlayerId = g.Key,
                TotalScore = g.Sum(a => a.Score),
                GamesPlayed = g.Count(),
                LastPlayedUtc = g.Max(a => a.CompletedAtUtc)
            })
            .Join(dbContext.Users,
                stats => stats.PlayerId,
                user => user.Id,
                (stats, user) => new LeaderboardEntryViewModel
                {
                    PlayerId = stats.PlayerId,
                    PlayerName = user.UserName ?? user.Email ?? "Unknown Player",
                    TotalScore = stats.TotalScore,
                    GamesPlayed = stats.GamesPlayed,
                    LastPlayedUtc = stats.LastPlayedUtc
                })
            .OrderByDescending(x => x.TotalScore)
            .ThenByDescending(x => x.GamesPlayed)
            .ThenBy(x => x.LastPlayedUtc)
            .ToListAsync();

        for (int i = 0; i < entries.Count; i++)
        {
            entries[i].Rank = i + 1;
        }

        return View(entries);
    }

    private async Task<List<CategoryCountDto>> GetTopFiveCategoriesAsync(int questionId)
    {
        return await dbContext.ResponseCategoryAssignments
            .Where(rca => rca.Response.QuestionId == questionId)
            .GroupBy(rca => new
            {
                rca.CanonicalCategoryId,
                rca.CanonicalCategory.Name // Adjust if your label property has a different name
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
}

public class CategoryCountDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int ResponseCount { get; set; }
}