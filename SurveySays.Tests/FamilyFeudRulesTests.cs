using SurveySays.Models;

namespace SurveySays.Tests;

/// <summary>
/// Covers Family Feud guess normalization, matching, duplicates, strikes, and score.
/// </summary>
public class FamilyFeudRulesTests
{
    [Fact]
    public void Normalize_TrimsAndCollapsesWhitespaceIncludingBlankInput()
    {
        Assert.Equal("Ice Cream", FamilyFeudRules.Normalize(" \t Ice   \n Cream  "));

        Assert.Equal(string.Empty, FamilyFeudRules.Normalize(null));
        Assert.Equal(string.Empty, FamilyFeudRules.Normalize(string.Empty));
        Assert.Equal(string.Empty, FamilyFeudRules.Normalize(" \t\r\n "));

        var blank = Apply(SampleBoard(), "   ");

        Assert.Equal(FamilyFeudGuessOutcome.Invalid, blank.Outcome);
        Assert.Equal(0, blank.StrikeCount);
        Assert.Empty(blank.WrongGuesses);
        Assert.Empty(blank.RevealedCategoryIds);
        Assert.Equal(0, blank.Score);
        Assert.Equal(FamilyFeudRoundStatus.InProgress, blank.Status);
    }

    [Fact]
    public void Apply_CategoryNameHit_IgnoresCaseAndSpacing()
    {
        var result = Apply(SampleBoard(), "  aPpLe   ");

        Assert.Equal(FamilyFeudGuessOutcome.Match, result.Outcome);
        Assert.Equal(1, result.MatchedCategoryId);
        Assert.Equal(10, result.PointsAwarded);
        Assert.Equal(10, result.Score);
        Assert.Equal([1], result.RevealedCategoryIds);
        Assert.Equal(0, result.StrikeCount);
        Assert.Equal(FamilyFeudRoundStatus.InProgress, result.Status);
    }

    [Fact]
    public void Apply_AliasHit_AwardsThatCategoryPoints()
    {
        var result = Apply(SampleBoard(), "  RED    fruit ");

        Assert.Equal(FamilyFeudGuessOutcome.Match, result.Outcome);
        Assert.Equal(1, result.MatchedCategoryId);
        Assert.Equal(10, result.PointsAwarded);
        Assert.Equal(10, result.Score);
        Assert.Equal([1], result.RevealedCategoryIds);
        Assert.Equal(0, result.StrikeCount);
    }

    [Fact]
    public void Apply_SeveralMatches_PreferHigherPointsThenLowerId()
    {
        var higherPoints = Apply(
            [
                Category(4, "Shared", 8),
                Category(9, "Other", 15, "shared")
            ],
            "  SHARED ");

        Assert.Equal(FamilyFeudGuessOutcome.Match, higherPoints.Outcome);
        Assert.Equal(9, higherPoints.MatchedCategoryId);
        Assert.Equal(15, higherPoints.PointsAwarded);
        Assert.Equal(15, higherPoints.Score);

        var lowerId = Apply(
            [
                Category(7, "Tie", 10),
                Category(3, "Later", 10, "tie")
            ],
            "TIE");

        Assert.Equal(FamilyFeudGuessOutcome.Match, lowerId.Outcome);
        Assert.Equal(3, lowerId.MatchedCategoryId);
        Assert.Equal(10, lowerId.PointsAwarded);
        Assert.Equal([3], lowerId.RevealedCategoryIds);
    }

    [Fact]
    public void Apply_RepeatedRevealedAnswerAndRepeatedMiss_AreDuplicates()
    {
        var revealedAgain = Apply(
            SampleBoard(),
            "  apple ",
            revealedCategoryIds: [1],
            strikeCount: 2);

        Assert.Equal(FamilyFeudGuessOutcome.Duplicate, revealedAgain.Outcome);
        Assert.Equal(2, revealedAgain.StrikeCount);
        Assert.Equal(10, revealedAgain.Score);
        Assert.Equal([1], revealedAgain.RevealedCategoryIds);
        Assert.Empty(revealedAgain.WrongGuesses);
        Assert.Equal(0, revealedAgain.PointsAwarded);
        Assert.Null(revealedAgain.MatchedCategoryId);
        Assert.Equal(FamilyFeudRoundStatus.InProgress, revealedAgain.Status);

        var repeatedMiss = Apply(
            SampleBoard(),
            "  NOT   here ",
            wrongGuesses: ["Not Here"],
            strikeCount: 1);

        Assert.Equal(FamilyFeudGuessOutcome.Duplicate, repeatedMiss.Outcome);
        Assert.Equal(1, repeatedMiss.StrikeCount);
        Assert.Equal(["Not Here"], repeatedMiss.WrongGuesses);
        Assert.Equal(0, repeatedMiss.Score);
        Assert.Equal(FamilyFeudRoundStatus.InProgress, repeatedMiss.Status);
    }

    [Fact]
    public void Apply_Miss_IncrementsStrikeCount()
    {
        var result = Apply(SampleBoard(), "  totally   wrong ", strikeCount: 1);

        Assert.Equal(FamilyFeudGuessOutcome.Miss, result.Outcome);
        Assert.Equal(2, result.StrikeCount);
        Assert.Equal(["totally wrong"], result.WrongGuesses);
        Assert.Equal(0, result.Score);
        Assert.Equal(0, result.PointsAwarded);
        Assert.Null(result.MatchedCategoryId);
        Assert.Equal(FamilyFeudRoundStatus.InProgress, result.Status);
    }

    [Fact]
    public void Apply_ThirdMiss_SetsLost()
    {
        var result = Apply(
            SampleBoard(),
            "  still   wrong ",
            wrongGuesses: ["nope", "nothing"],
            strikeCount: 2);

        Assert.Equal(FamilyFeudGuessOutcome.Miss, result.Outcome);
        Assert.Equal(3, result.StrikeCount);
        Assert.Equal(["nope", "nothing", "still wrong"], result.WrongGuesses);
        Assert.Equal(0, result.Score);
        Assert.Equal(FamilyFeudRoundStatus.Lost, result.Status);
    }

    [Fact]
    public void Apply_FifthReveal_SetsWonWithFewerThanThreeStrikes()
    {
        var result = Apply(
            SampleBoard(),
            " elderberry ",
            revealedCategoryIds: [1, 2, 3, 4],
            strikeCount: 1);

        Assert.Equal(FamilyFeudGuessOutcome.Match, result.Outcome);
        Assert.Equal(5, result.MatchedCategoryId);
        Assert.Equal(50, result.PointsAwarded);
        Assert.Equal(150, result.Score);
        Assert.Equal(1, result.StrikeCount);
        Assert.Equal([1, 2, 3, 4, 5], result.RevealedCategoryIds);
        Assert.Equal(FamilyFeudRoundStatus.Won, result.Status);
    }

    [Fact]
    public void Apply_AlreadyComplete_LeavesScoreAndStrikesUnchanged()
    {
        var won = Apply(
            SampleBoard(),
            "banana",
            revealedCategoryIds: [1, 3],
            wrongGuesses: ["nope"],
            strikeCount: 2,
            status: FamilyFeudRoundStatus.Won);

        Assert.Equal(FamilyFeudGuessOutcome.AlreadyComplete, won.Outcome);
        Assert.Equal(2, won.StrikeCount);
        Assert.Equal(40, won.Score);
        Assert.Equal([1, 3], won.RevealedCategoryIds);
        Assert.Equal(["nope"], won.WrongGuesses);
        Assert.Equal(FamilyFeudRoundStatus.Won, won.Status);
        Assert.Equal(0, won.PointsAwarded);

        var lost = Apply(
            SampleBoard(),
            "   ",
            revealedCategoryIds: [2],
            strikeCount: 3,
            status: FamilyFeudRoundStatus.Lost);

        Assert.Equal(FamilyFeudGuessOutcome.AlreadyComplete, lost.Outcome);
        Assert.Equal(3, lost.StrikeCount);
        Assert.Equal(20, lost.Score);
        Assert.Equal([2], lost.RevealedCategoryIds);
        Assert.Equal(FamilyFeudRoundStatus.Lost, lost.Status);
    }

    [Fact]
    public void Apply_Score_EqualsOnlyRevealedPointValues()
    {
        var miss = Apply(
            SampleBoard(),
            "unknown",
            revealedCategoryIds: [2, 4]);

        Assert.Equal(FamilyFeudGuessOutcome.Miss, miss.Outcome);
        Assert.Equal(60, miss.Score);
        Assert.Equal([2, 4], miss.RevealedCategoryIds);

        var match = Apply(
            SampleBoard(),
            "apple",
            revealedCategoryIds: [2, 4]);

        Assert.Equal(FamilyFeudGuessOutcome.Match, match.Outcome);
        Assert.Equal(70, match.Score);
        Assert.Equal(10, match.PointsAwarded);
        Assert.Equal([2, 4, 1], match.RevealedCategoryIds);
    }

    private static FamilyFeudGuessResult Apply(
        IReadOnlyList<FamilyFeudBoardCategory> board,
        string? rawGuess,
        IReadOnlyList<int>? revealedCategoryIds = null,
        IReadOnlyList<string>? wrongGuesses = null,
        int strikeCount = 0,
        FamilyFeudRoundStatus status = FamilyFeudRoundStatus.InProgress)
    {
        return FamilyFeudRules.Apply(
            board,
            revealedCategoryIds ?? [],
            wrongGuesses ?? [],
            strikeCount,
            status,
            rawGuess);
    }

    private static FamilyFeudBoardCategory[] SampleBoard()
    {
        return
        [
            Category(1, "Apple", 10, "red fruit"),
            Category(2, "Banana", 20),
            Category(3, "Cherry", 30),
            Category(4, "Date", 40),
            Category(5, "Elderberry", 50)
        ];
    }

    private static FamilyFeudBoardCategory Category(
        int categoryId,
        string name,
        int points,
        params string[] aliases)
    {
        return new FamilyFeudBoardCategory
        {
            CategoryId = categoryId,
            Name = name,
            Points = points,
            Aliases = aliases
        };
    }
}
