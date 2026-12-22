namespace SurveySays.Models;

/// <summary>
/// Outcome of applying one guess to a Family Feud round.
/// </summary>
public enum FamilyFeudGuessOutcome
{
    Invalid,
    Match,
    Miss,
    Duplicate,
    AlreadyComplete
}

/// <summary>
/// Whether a round is still accepting guesses, or has been won or lost.
/// The round entity uses this same enum so rules and storage share one status.
/// </summary>
public enum FamilyFeudRoundStatus
{
    InProgress,
    Won,
    Lost
}

/// <summary>
/// One snapshotted board category passed into <see cref="FamilyFeudRules.Apply"/>.
/// Point values are the counts stored on the round.
/// </summary>
public class FamilyFeudBoardCategory
{
    /// <summary>Gets the canonical category id.</summary>
    public int CategoryId { get; init; }

    /// <summary>Gets the category name a player can guess.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets the snapshotted response count awarded when this category is revealed.</summary>
    public int Points { get; init; }

    /// <summary>
    /// Gets answer texts assigned to this category.
    /// They match a guess only after the same whitespace normalization.
    /// </summary>
    public IReadOnlyList<string> Aliases { get; init; } = [];
}

/// <summary>
/// Next round state after one guess, plus one sentence a screen reader can read aloud.
/// </summary>
public class FamilyFeudGuessResult
{
    /// <summary>Gets how the guess was classified.</summary>
    public FamilyFeudGuessOutcome Outcome { get; init; }

    /// <summary>Gets revealed category ids, in the order they were revealed.</summary>
    public IReadOnlyList<int> RevealedCategoryIds { get; init; } = [];

    /// <summary>Gets normalized misses. Duplicates are not appended.</summary>
    public IReadOnlyList<string> WrongGuesses { get; init; } = [];

    /// <summary>Gets the strike count after this guess. Range is 0 through <see cref="FamilyFeudRules.MaxStrikes"/>.</summary>
    public int StrikeCount { get; init; }

    /// <summary>Gets the sum of snapshotted points for revealed categories.</summary>
    public int Score { get; init; }

    /// <summary>Gets the round status after this guess.</summary>
    public FamilyFeudRoundStatus Status { get; init; }

    /// <summary>Gets the category revealed by a match, or null for every other outcome.</summary>
    public int? MatchedCategoryId { get; init; }

    /// <summary>Gets points awarded by a match, or zero for every other outcome.</summary>
    public int PointsAwarded { get; init; }

    /// <summary>Gets one sentence describing the outcome.</summary>
    public string Announcement { get; init; } = string.Empty;
}

/// <summary>
/// Match, duplicate, strike, and score rules for Family Feud.
/// This type does not read the database or the clock.
/// </summary>
public static class FamilyFeudRules
{
    /// <summary>Categories on a board. Revealing this many wins the round.</summary>
    public const int BoardSize = 5;

    /// <summary>Misses that end the round as lost.</summary>
    public const int MaxStrikes = 3;

    /// <summary>
    /// Trims a guess and collapses internal whitespace to a single space.
    /// Blank input becomes an empty string. Casing is left unchanged.
    /// </summary>
    /// <param name="guess">Raw player text. Null is treated as blank.</param>
    public static string Normalize(string? guess)
    {
        if (string.IsNullOrWhiteSpace(guess))
        {
            return string.Empty;
        }

        return string.Join(
            ' ',
            guess.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>
    /// Applies one raw guess to a snapshotted board.
    /// A won or lost round is rejected. Empty input is invalid and is not a strike.
    /// </summary>
    /// <param name="board">Snapshotted categories, including names, points, and aliases.</param>
    /// <param name="revealedCategoryIds">Category ids already revealed, in reveal order.</param>
    /// <param name="wrongGuesses">Normalized misses already recorded.</param>
    /// <param name="strikeCount">Strikes already recorded.</param>
    /// <param name="status">Status before this guess.</param>
    /// <param name="rawGuess">Text the player submitted.</param>
    public static FamilyFeudGuessResult Apply(
        IReadOnlyList<FamilyFeudBoardCategory> board,
        IReadOnlyList<int> revealedCategoryIds,
        IReadOnlyList<string> wrongGuesses,
        int strikeCount,
        FamilyFeudRoundStatus status,
        string? rawGuess)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(revealedCategoryIds);
        ArgumentNullException.ThrowIfNull(wrongGuesses);

        var score = ScoreRevealed(board, revealedCategoryIds);
        if (status != FamilyFeudRoundStatus.InProgress)
        {
            return Copy(
                FamilyFeudGuessOutcome.AlreadyComplete,
                revealedCategoryIds,
                wrongGuesses,
                strikeCount,
                score,
                status,
                matchedCategoryId: null,
                pointsAwarded: 0,
                "This round is already complete.");
        }

        var normalizedGuess = Normalize(rawGuess);
        if (normalizedGuess.Length == 0)
        {
            return Copy(
                FamilyFeudGuessOutcome.Invalid,
                revealedCategoryIds,
                wrongGuesses,
                strikeCount,
                score,
                status,
                matchedCategoryId: null,
                pointsAwarded: 0,
                "Enter a guess.");
        }

        var unrevealedMatch = ChooseBestMatch(board, revealedCategoryIds, normalizedGuess, revealed: false);
        if (unrevealedMatch is not null)
        {
            var nextRevealed = new int[revealedCategoryIds.Count + 1];
            for (var i = 0; i < revealedCategoryIds.Count; i++)
            {
                nextRevealed[i] = revealedCategoryIds[i];
            }

            nextRevealed[^1] = unrevealedMatch.CategoryId;

            var won = CountRevealed(board, nextRevealed) >= BoardSize;
            var nextStatus = won ? FamilyFeudRoundStatus.Won : FamilyFeudRoundStatus.InProgress;
            var announcement = won
                ? $"{unrevealedMatch.Name} is correct for {FormatPoints(unrevealedMatch.Points)} and the round is won."
                : $"{unrevealedMatch.Name} is correct for {FormatPoints(unrevealedMatch.Points)}.";

            return Copy(
                FamilyFeudGuessOutcome.Match,
                nextRevealed,
                wrongGuesses,
                strikeCount,
                ScoreRevealed(board, nextRevealed),
                nextStatus,
                unrevealedMatch.CategoryId,
                unrevealedMatch.Points,
                announcement);
        }

        var revealedMatch = ChooseBestMatch(board, revealedCategoryIds, normalizedGuess, revealed: true);
        if (revealedMatch is not null || IsRepeatedMiss(wrongGuesses, normalizedGuess))
        {
            var announcement = revealedMatch is not null
                ? $"{revealedMatch.Name} was already revealed."
                : "That guess was already tried.";

            return Copy(
                FamilyFeudGuessOutcome.Duplicate,
                revealedCategoryIds,
                wrongGuesses,
                strikeCount,
                score,
                status,
                matchedCategoryId: null,
                pointsAwarded: 0,
                announcement);
        }

        var nextStrikes = strikeCount + 1;
        var lost = nextStrikes >= MaxStrikes;
        var nextWrong = new string[wrongGuesses.Count + 1];
        for (var i = 0; i < wrongGuesses.Count; i++)
        {
            nextWrong[i] = wrongGuesses[i];
        }

        nextWrong[^1] = normalizedGuess;

        var missAnnouncement = lost
            ? $"That is a miss, strike {nextStrikes} of {MaxStrikes}, and the round is lost."
            : $"That is a miss, strike {nextStrikes} of {MaxStrikes}.";

        return Copy(
            FamilyFeudGuessOutcome.Miss,
            revealedCategoryIds,
            nextWrong,
            nextStrikes,
            score,
            lost ? FamilyFeudRoundStatus.Lost : FamilyFeudRoundStatus.InProgress,
            matchedCategoryId: null,
            pointsAwarded: 0,
            missAnnouncement);
    }

    /// <summary>
    /// Higher snapshotted points win. The lower category id breaks a tie
    /// when several unrevealed categories match the same guess.
    /// </summary>
    private static FamilyFeudBoardCategory? ChooseBestMatch(
        IReadOnlyList<FamilyFeudBoardCategory> board,
        IReadOnlyList<int> revealedCategoryIds,
        string normalizedGuess,
        bool revealed)
    {
        FamilyFeudBoardCategory? best = null;
        foreach (var category in board)
        {
            var isRevealed = ContainsId(revealedCategoryIds, category.CategoryId);
            if (isRevealed != revealed || !Matches(category, normalizedGuess))
            {
                continue;
            }

            if (best is null
                || category.Points > best.Points
                || (category.Points == best.Points && category.CategoryId < best.CategoryId))
            {
                best = category;
            }
        }

        return best;
    }

    private static bool Matches(FamilyFeudBoardCategory category, string normalizedGuess)
    {
        if (EqualsNormalized(category.Name, normalizedGuess))
        {
            return true;
        }

        foreach (var alias in category.Aliases)
        {
            if (EqualsNormalized(alias, normalizedGuess))
            {
                return true;
            }
        }

        return false;
    }

    private static bool EqualsNormalized(string? text, string normalizedGuess)
    {
        return string.Equals(Normalize(text), normalizedGuess, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsRepeatedMiss(IReadOnlyList<string> wrongGuesses, string normalizedGuess)
    {
        foreach (var previous in wrongGuesses)
        {
            if (EqualsNormalized(previous, normalizedGuess))
            {
                return true;
            }
        }

        return false;
    }

    private static int ScoreRevealed(
        IReadOnlyList<FamilyFeudBoardCategory> board,
        IReadOnlyList<int> revealedCategoryIds)
    {
        var score = 0;
        var scoredIds = new HashSet<int>();
        foreach (var category in board)
        {
            if (!scoredIds.Add(category.CategoryId))
            {
                continue;
            }

            if (ContainsId(revealedCategoryIds, category.CategoryId))
            {
                score += category.Points;
            }
        }

        return score;
    }

    private static int CountRevealed(
        IReadOnlyList<FamilyFeudBoardCategory> board,
        IReadOnlyList<int> revealedCategoryIds)
    {
        var count = 0;
        var countedIds = new HashSet<int>();
        foreach (var category in board)
        {
            if (!countedIds.Add(category.CategoryId))
            {
                continue;
            }

            if (ContainsId(revealedCategoryIds, category.CategoryId))
            {
                count++;
            }
        }

        return count;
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

    private static string FormatPoints(int points)
    {
        return points == 1 ? "1 point" : $"{points} points";
    }

    private static FamilyFeudGuessResult Copy(
        FamilyFeudGuessOutcome outcome,
        IReadOnlyList<int> revealedCategoryIds,
        IReadOnlyList<string> wrongGuesses,
        int strikeCount,
        int score,
        FamilyFeudRoundStatus status,
        int? matchedCategoryId,
        int pointsAwarded,
        string announcement)
    {
        return new FamilyFeudGuessResult
        {
            Outcome = outcome,
            RevealedCategoryIds = revealedCategoryIds.ToArray(),
            WrongGuesses = wrongGuesses.ToArray(),
            StrikeCount = strikeCount,
            Score = score,
            Status = status,
            MatchedCategoryId = matchedCategoryId,
            PointsAwarded = pointsAwarded,
            Announcement = announcement
        };
    }
}
