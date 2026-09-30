using System.ComponentModel.DataAnnotations;
using SurveySays.Models.DbModels;

namespace SurveySays.Models.ViewModels;

/// <summary>
/// Used for the user's Index/List table view.
/// </summary>
public class QuestionListItemViewModel
{
    public int Id { get; set; }
    public string Prompt { get; set; } = string.Empty;
    public QuestionType Type { get; set; }
    public QuestionStatus Status { get; set; }

    [Display(Name = "Created (UTC)")]
    public DateTime CreatedAtUtc { get; set; }

    [Display(Name = "Last Updated (UTC)")]
    public DateTime UpdatedAtUtc { get; set; }

    public RejectionReason? RejectionReason { get; set; }
    public string? RejectionNote { get; set; }
}