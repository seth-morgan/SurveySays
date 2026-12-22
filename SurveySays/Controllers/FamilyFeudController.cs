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
/// Player pages for Family Feud. A guess is a form post to <see cref="Guess"/>.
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
    /// Scores one guess and redirects back to the play page.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Guess(FamilyFeudGuessForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Enter a guess.";
            return RedirectToAction(nameof(Index));
        }

        var currentUserId = userManager.GetUserId(User);
        if (currentUserId == null)
        {
            return Unauthorized();
        }

        var round = await dbContext.FamilyFeudRounds
            .Include(existing => existing.Question)
            .FirstOrDefaultAsync(existing => existing.Id == form.RoundId, cancellationToken);

        if (round == null)
        {
            return NotFound();
        }

        if (round.PlayerId != currentUserId)
        {
            return Forbid();
        }

        // A deactivated question must not accept guesses or change the stored round.
        if (!round.Question.IsFamilyFeudActive)
        {
            TempData["Error"] = "This Family Feud round is no longer active.";
            return RedirectToAction(nameof(Index));
        }

        var board = await LoadBoardAsync(round, cancellationToken);
        var result = FamilyFeudRules.Apply(
            board,
            round.RevealedCategoryIds,
            round.WrongGuesses,
            round.StrikeCount,
            round.Status,
            form.Guess);

        if (result.Outcome == FamilyFeudGuessOutcome.Invalid
            || result.Outcome == FamilyFeudGuessOutcome.AlreadyComplete)
        {
            TempData["Announcement"] = result.Announcement;
            return RedirectToAction(nameof(Index));
        }

        var finished = round.Status == FamilyFeudRoundStatus.InProgress
            && result.Status != FamilyFeudRoundStatus.InProgress;

        round.RevealedCategoryIds = result.RevealedCategoryIds.ToArray();
        round.WrongGuesses = result.WrongGuesses.ToArray();
        round.Score = result.Score;
        round.StrikeCount = result.StrikeCount;
        round.Status = result.Status;
        round.UpdatedAtUtc = DateTime.UtcNow;
        if (finished)
        {
            round.CompletedAtUtc = DateTime.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["Announcement"] = result.Announcement;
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

    /// <summary>
    /// Lists the active Family Feud question and eligible questions for activation.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Manage(CancellationToken cancellationToken)
    {
        var activeQuestion = await dbContext.Questions
            .AsNoTracking()
            .FirstOrDefaultAsync(question => question.IsFamilyFeudActive, cancellationToken);

        ActiveGameStatsViewModel? activeStats = null;
        if (activeQuestion != null)
        {
            var rounds = await dbContext.FamilyFeudRounds
                .AsNoTracking()
                .Where(round => round.QuestionId == activeQuestion.Id)
                .ToListAsync(cancellationToken);

            activeStats = new ActiveGameStatsViewModel
            {
                QuestionId = activeQuestion.Id,
                QuestionText = activeQuestion.Prompt,
                AttemptCount = rounds.Count,
                AverageScore = rounds.Count > 0 ? rounds.Average(round => round.Score) : 0.0,
                TopFiveCategories = await GetTopFiveCategoriesAsync(activeQuestion.Id, cancellationToken)
            };
        }

        var candidateQuestions = await dbContext.Questions
            .AsNoTracking()
            .Where(question => question.Status == QuestionStatus.Approved && !question.IsFamilyFeudActive)
            .OrderBy(question => question.Prompt)
            .ToListAsync(cancellationToken);

        var eligibleOptions = new List<EligibleQuestionOptionViewModel>();
        foreach (var question in candidateQuestions)
        {
            var topFive = await GetTopFiveCategoriesAsync(question.Id, cancellationToken);
            if (topFive.Count >= FamilyFeudRules.BoardSize)
            {
                eligibleOptions.Add(new EligibleQuestionOptionViewModel
                {
                    QuestionId = question.Id,
                    QuestionText = question.Prompt,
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

    /// <summary>
    /// Makes one approved question the active Family Feud round and clears every other active flag.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Activate(int questionId, CancellationToken cancellationToken)
    {
        var target = await dbContext.Questions
            .FirstOrDefaultAsync(question => question.Id == questionId, cancellationToken);

        if (target == null || target.Status != QuestionStatus.Approved)
        {
            TempData["Error"] = "Selected question is invalid or not approved.";
            return RedirectToAction(nameof(Manage));
        }

        var topFive = await GetTopFiveCategoriesAsync(questionId, cancellationToken);
        if (topFive.Count < FamilyFeudRules.BoardSize)
        {
            TempData["Error"] = "Question must have at least 5 distinct categorized responses.";
            return RedirectToAction(nameof(Manage));
        }

        var currentlyActive = await dbContext.Questions
            .Where(question => question.IsFamilyFeudActive)
            .ToListAsync(cancellationToken);

        foreach (var question in currentlyActive)
        {
            question.IsFamilyFeudActive = false;
        }

        target.IsFamilyFeudActive = true;
        await dbContext.SaveChangesAsync(cancellationToken);

        TempData["Success"] = "Family Feud activated.";
        return RedirectToAction(nameof(Manage));
    }

    /// <summary>
    /// Clears the Family Feud active flag on one question. Stored rounds are left in place.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Deactivate(int questionId, CancellationToken cancellationToken)
    {
        var target = await dbContext.Questions
            .FirstOrDefaultAsync(question => question.Id == questionId, cancellationToken);

        if (target != null)
        {
            target.IsFamilyFeudActive = false;
            await dbContext.SaveChangesAsync(cancellationToken);
            TempData["Success"] = "Family Feud deactivated.";
        }

        return RedirectToAction(nameof(Manage));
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

    private async Task<List<FamilyFeudBoardCategory>> LoadBoardAsync(
        FamilyFeudRound round,
        CancellationToken cancellationToken)
    {
        var boardIds = round.BoardCategoryIds;
        var names = await dbContext.CanonicalCategories
            .AsNoTracking()
            .Where(category => boardIds.Contains(category.Id))
            .ToDictionaryAsync(category => category.Id, category => category.Name, cancellationToken);

        var aliasRows = await dbContext.ResponseCategoryAssignments
            .AsNoTracking()
            .Where(assignment =>
                boardIds.Contains(assignment.CanonicalCategoryId)
                && assignment.Response.QuestionId == round.QuestionId)
            .Select(assignment => new
            {
                assignment.CanonicalCategoryId,
                assignment.Response.AnswerText
            })
            .ToListAsync(cancellationToken);

        var aliases = aliasRows
            .GroupBy(row => row.CanonicalCategoryId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<string>)group.Select(row => row.AnswerText).ToArray());

        var board = new List<FamilyFeudBoardCategory>(boardIds.Length);
        for (var index = 0; index < boardIds.Length; index++)
        {
            var categoryId = boardIds[index];
            var points = index < round.BoardPointValues.Length
                ? round.BoardPointValues[index]
                : 0;

            board.Add(new FamilyFeudBoardCategory
            {
                CategoryId = categoryId,
                Name = names.GetValueOrDefault(categoryId) ?? string.Empty,
                Points = points,
                Aliases = aliases.TryGetValue(categoryId, out var texts) ? texts : []
            });
        }

        return board;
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
