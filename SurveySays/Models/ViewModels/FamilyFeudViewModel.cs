using System.ComponentModel.DataAnnotations;
using SurveySays.Models;

namespace SurveySays.Models.ViewModels;

/// <summary>
/// Which play-page state to render for the signed-in player.
/// </summary>
public enum FamilyFeudPlayState
{
    Unavailable,
    Ready,
    InProgress,
    Completed
}

/// <summary>
/// Play page for one Family Feud round. Hidden answers are not included.
/// </summary>
public class FamilyFeudViewModel
{
    /// <summary>Gets or sets whether the page is unavailable, ready, in progress, or completed.</summary>
    public FamilyFeudPlayState State { get; set; } = FamilyFeudPlayState.Unavailable;

    /// <summary>Gets or sets the active question id. Zero when no question is active.</summary>
    public int QuestionId { get; set; }

    /// <summary>Gets or sets the question prompt.</summary>
    public string QuestionText { get; set; } = string.Empty;

    /// <summary>Gets or sets the stored round id. Zero before a round starts.</summary>
    public int RoundId { get; set; }

    /// <summary>Gets or sets the snapshotted score for revealed answers.</summary>
    public int Score { get; set; }

    /// <summary>Gets or sets how many misses have been recorded.</summary>
    public int StrikeCount { get; set; }

    /// <summary>Gets or sets the strike count that loses the round.</summary>
    public int MaxStrikes { get; set; } = FamilyFeudRules.MaxStrikes;

    /// <summary>Gets or sets when a won or lost round finished, in UTC.</summary>
    public DateTime? CompletedAtUtc { get; set; }

    /// <summary>Gets or sets the stored round status once a round exists.</summary>
    public FamilyFeudRoundStatus? RoundStatus { get; set; }

    /// <summary>Gets or sets the five board slots. Hidden slots carry rank only.</summary>
    public List<FamilyFeudSlotViewModel> Slots { get; set; } = [];
}

/// <summary>
/// One board slot. Name and points are set only after that answer is revealed.
/// </summary>
public class FamilyFeudSlotViewModel
{
    /// <summary>Gets or sets the 1-based rank.</summary>
    public int Rank { get; set; }

    /// <summary>Gets or sets whether this answer has been revealed.</summary>
    public bool IsRevealed { get; set; }

    /// <summary>Gets or sets the category name. Null while the slot is hidden.</summary>
    public string? CategoryName { get; set; }

    /// <summary>Gets or sets the snapshotted points. Null while the slot is hidden.</summary>
    public int? Points { get; set; }
}

/// <summary>
/// The round id and guess text posted by the play page.
/// </summary>
public class FamilyFeudGuessForm
{
    /// <summary>Gets or sets the round being guessed.</summary>
    [Range(1, int.MaxValue)]
    public int RoundId { get; set; }

    /// <summary>Gets or sets the raw guess. Blank text is rejected and is not a strike.</summary>
    [Required]
    [StringLength(200)]
    public string Guess { get; set; } = string.Empty;
}
