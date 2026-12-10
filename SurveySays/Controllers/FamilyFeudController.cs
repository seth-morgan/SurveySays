using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SurveySays.Data;
using SurveySays.Models;
using SurveySays.Models.DbModels;
using SurveySays.Models.ViewModels;

namespace SurveySays.Controllers;

/// <summary>
/// Player pages for Family Feud. Guesses are submitted through the JSON API, not this controller.
/// </summary>
[Authorize]
public class FamilyFeudController : Controller
{
    private readonly ApplicationDbContext dbContext;
    private readonly UserManager<ApplicationUser> userManager;

    public FamilyFeudController(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager)
    {
        this.dbContext = dbContext;
        this.userManager = userManager;
    }

    /// <summary>
    /// Shows the active round, a start form, or an unavailable state.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var currentUserId = userManager.GetUserId(User);
        if (currentUserId == null)
        {
            return Unauthorized();
        }

        var activeQuestion = await dbContext.Questions
            .AsNoTracking()
            .FirstOrDefaultAsync(question => question.IsFamilyFeudActive, cancellationToken);

        if (activeQuestion == null)
        {
            return View(new FamilyFeudViewModel
            {
                State = FamilyFeudPlayState.Unavailable
            });
        }

        var round = await dbContext.FamilyFeudRounds
            .AsNoTracking()
            .FirstOrDefaultAsync(
                existing => existing.PlayerId == currentUserId && existing.QuestionId == activeQuestion.Id,
                cancellationToken);

        if (round == null)
        {
            return View(new FamilyFeudViewModel
            {
                State = FamilyFeudPlayState.Ready,
                QuestionId = activeQuestion.Id,
                QuestionText = activeQuestion.Prompt
            });
        }

        return View(await BuildRoundViewModelAsync(activeQuestion.Prompt, round, cancellationToken));
    }

    /// <summary>
    /// Starts one round for the signed-in player when the active question still has five answers.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(int questionId, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "That Family Feud round is no longer active.";
            return RedirectToAction(nameof(Index));
        }

        var currentUserId = userManager.GetUserId(User);
        if (currentUserId == null)
        {
            return Unauthorized();
        }

        var activeQuestion = await dbContext.Questions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                question => question.Id == questionId
                    && question.IsFamilyFeudActive
                    && question.Status == QuestionStatus.Approved,
                cancellationToken);

        if (activeQuestion == null)
        {
            TempData["Error"] = "That Family Feud round is no longer active.";
            return RedirectToAction(nameof(Index));
        }

        var alreadyStarted = await dbContext.FamilyFeudRounds
            .AsNoTracking()
            .AnyAsync(
                existing => existing.PlayerId == currentUserId && existing.QuestionId == questionId,
                cancellationToken);

        if (alreadyStarted)
        {
            return RedirectToAction(nameof(Index));
        }

        var topFive = await GetTopFiveCategoriesAsync(questionId, cancellationToken);
        if (topFive.Count < FamilyFeudRules.BoardSize)
        {
            TempData["Error"] = "This question does not have enough categorized responses.";
            return RedirectToAction(nameof(Index));
        }

        var now = DateTime.UtcNow;
        dbContext.FamilyFeudRounds.Add(new FamilyFeudRound
        {
            PlayerId = currentUserId,
            QuestionId = questionId,
            BoardCategoryIds = topFive.Select(category => category.CategoryId).ToArray(),
            BoardPointValues = topFive.Select(category => category.ResponseCount).ToArray(),
            RevealedCategoryIds = [],
            WrongGuesses = [],
            Score = 0,
            StrikeCount = 0,
            Status = FamilyFeudRoundStatus.InProgress,
            StartedAtUtc = now,
            UpdatedAtUtc = now
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            // Two starts can both pass the existence check. The unique index keeps one round.
            return RedirectToAction(nameof(Index));
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Lists total scores for finished rounds. In-progress rounds stay off the board.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Leaderboard(CancellationToken cancellationToken)
    {
        var entries = await dbContext.FamilyFeudRounds
            .AsNoTracking()
            .Where(round =>
                round.Status == FamilyFeudRoundStatus.Won
                || round.Status == FamilyFeudRoundStatus.Lost)
            .GroupBy(round => round.PlayerId)
            .Select(group => new
            {
                PlayerId = group.Key,
                TotalScore = group.Sum(round => round.Score),
                GamesPlayed = group.Count(),
                LastPlayedUtc = group.Max(round => round.CompletedAtUtc)
            })
            .Join(
                dbContext.Users,
                stats => stats.PlayerId,
                user => user.Id,
                (stats, user) => new LeaderboardEntryViewModel
                {
                    PlayerId = stats.PlayerId,
                    PlayerName = user.UserName ?? user.Email ?? "Unknown Player",
                    TotalScore = stats.TotalScore,
                    GamesPlayed = stats.GamesPlayed,
                    LastPlayedUtc = stats.LastPlayedUtc ?? DateTime.MinValue
                })
            .OrderByDescending(entry => entry.TotalScore)
            .ThenByDescending(entry => entry.GamesPlayed)
            .ThenBy(entry => entry.LastPlayedUtc)
            .ToListAsync(cancellationToken);

        for (var i = 0; i < entries.Count; i++)
        {
            entries[i].Rank = i + 1;
        }

        return View(entries);
    }

    private async Task<FamilyFeudViewModel> BuildRoundViewModelAsync(
        string questionText,
        FamilyFeudRound round,
        CancellationToken cancellationToken)
    {
        var revealedIds = round.RevealedCategoryIds;
        var names = await dbContext.CanonicalCategories
            .AsNoTracking()
            .Where(category => revealedIds.Contains(category.Id))
            .ToDictionaryAsync(category => category.Id, category => category.Name, cancellationToken);

        var slots = new List<FamilyFeudSlotViewModel>(FamilyFeudRules.BoardSize);
        var boardCount = Math.Min(round.BoardCategoryIds.Length, round.BoardPointValues.Length);
        for (var rank = 1; rank <= FamilyFeudRules.BoardSize; rank++)
        {
            var index = rank - 1;
            if (index >= boardCount)
            {
                slots.Add(new FamilyFeudSlotViewModel { Rank = rank });
                continue;
            }

            var categoryId = round.BoardCategoryIds[index];
            var revealed = ContainsId(revealedIds, categoryId);
            slots.Add(new FamilyFeudSlotViewModel
            {
                Rank = rank,
                IsRevealed = revealed,
                CategoryName = revealed ? names.GetValueOrDefault(categoryId) : null,
                Points = revealed ? round.BoardPointValues[index] : null
            });
        }

        var inProgress = round.Status == FamilyFeudRoundStatus.InProgress;
        return new FamilyFeudViewModel
        {
            State = inProgress ? FamilyFeudPlayState.InProgress : FamilyFeudPlayState.Completed,
            QuestionId = round.QuestionId,
            QuestionText = questionText,
            RoundId = round.Id,
            Score = round.Score,
            StrikeCount = round.StrikeCount,
            MaxStrikes = FamilyFeudRules.MaxStrikes,
            CompletedAtUtc = round.CompletedAtUtc,
            RoundStatus = round.Status,
            Slots = slots
        };
    }

    /// <summary>
    /// Same top-five count used by Ordering Game: response count descending, then category id.
    /// </summary>
    private async Task<List<CategoryCountDto>> GetTopFiveCategoriesAsync(
        int questionId,
        CancellationToken cancellationToken)
    {
        return await dbContext.ResponseCategoryAssignments
            .AsNoTracking()
            .Where(assignment => assignment.Response.QuestionId == questionId)
            .GroupBy(assignment => new
            {
                assignment.CanonicalCategoryId,
                assignment.CanonicalCategory.Name
            })
            .Select(group => new CategoryCountDto
            {
                CategoryId = group.Key.CanonicalCategoryId,
                CategoryName = group.Key.Name,
                ResponseCount = group.Count()
            })
            .OrderByDescending(category => category.ResponseCount)
            .ThenBy(category => category.CategoryId)
            .Take(FamilyFeudRules.BoardSize)
            .ToListAsync(cancellationToken);
    }

    private static bool ContainsId(IReadOnlyList<int> ids, int categoryId)
    {
        foreach (var id in ids)
        {
            if (id == categoryId)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        for (Exception? current = exception; current != null; current = current.InnerException)
        {
            if (current is PostgresException postgres
                && postgres.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return true;
            }
        }

        return false;
    }
}
