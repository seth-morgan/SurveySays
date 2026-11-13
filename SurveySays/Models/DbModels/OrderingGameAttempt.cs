using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace SurveySays.Models.DbModels;

[Index(nameof(PlayerId), nameof(QuestionId), IsUnique = true)]
public class OrderingGameAttempt
{
    public int Id { get; set; }

    [Required]
    [ForeignKey(nameof(PlayerId))]
    public string PlayerId { get; set; } = string.Empty;

    [Required]
    [ForeignKey(nameof(QuestionId))]
    public int QuestionId { get; set; }

    [ForeignKey(nameof(QuestionId))]
    public Question Question { get; set; } = null!;

    [Required]
    public int[] OrderedCategoryIds { get; set; } = Array.Empty<int>();

    [Required]
    public int[] CorrectCategoryIds { get; set; } = Array.Empty<int>();

    [Range(0, 5)]
    public int Score { get; set; }

    [Required]
    public DateTime CompletedAtUtc { get; set; } = DateTime.UtcNow;
}