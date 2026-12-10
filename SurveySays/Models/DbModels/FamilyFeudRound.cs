using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using SurveySays.Models;

namespace SurveySays.Models.DbModels;

/// <summary>
/// One Family Feud round for a player and an approved question.
/// The board is snapshotted so later category edits do not change points or rank.
/// </summary>
// One round per player per question. The unique index also blocks a double-start race.
[Index(nameof(PlayerId), nameof(QuestionId), IsUnique = true)]
public class FamilyFeudRound
{
    public int Id { get; set; }

    /// <summary>Gets or sets the signed-in player who owns this round.</summary>
    [Required]
    [ForeignKey(nameof(PlayerId))]
    public string PlayerId { get; set; } = string.Empty;

    /// <summary>Gets or sets the question whose top five answers were snapshotted.</summary>
    [Required]
    [ForeignKey(nameof(QuestionId))]
    public int QuestionId { get; set; }

    /// <summary>Gets or sets the question this round belongs to. Required so deleting the question deletes the round.</summary>
    [ForeignKey(nameof(QuestionId))]
    public Question Question { get; set; } = null!;

    /// <summary>
    /// Gets or sets category ids in rank order.
    /// Stays the same length as <see cref="BoardPointValues"/>.
    /// </summary>
    [Required]
    public int[] BoardCategoryIds { get; set; } = [];

    /// <summary>
    /// Gets or sets snapshotted response counts, aligned by index with <see cref="BoardCategoryIds"/>.
    /// </summary>
    [Required]
    public int[] BoardPointValues { get; set; } = [];

    /// <summary>Gets or sets category ids revealed so far, in reveal order.</summary>
    [Required]
    public int[] RevealedCategoryIds { get; set; } = [];

    /// <summary>Gets or sets normalized misses. A repeated miss is not stored again.</summary>
    [Required]
    public string[] WrongGuesses { get; set; } = [];

    /// <summary>Gets or sets the sum of snapshotted points for revealed categories.</summary>
    public int Score { get; set; }

    /// <summary>Gets or sets how many misses have been recorded. The third miss loses the round.</summary>
    [Range(0, 3)]
    public int StrikeCount { get; set; }

    /// <summary>Gets or sets whether the round is in progress, won, or lost.</summary>
    public FamilyFeudRoundStatus Status { get; set; } = FamilyFeudRoundStatus.InProgress;

    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Gets or sets when the round was won or lost. Null while it is in progress.</summary>
    public DateTime? CompletedAtUtc { get; set; }
}
