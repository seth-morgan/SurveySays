using System.ComponentModel.DataAnnotations;
using SurveySays.Models.DbModels;

namespace SurveySays.Models.ViewModels;

/// <summary>
/// Used for Create and Edit forms. Excludes extra fields for security.
/// </summary>
public class QuestionInputViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Please provide a question prompt.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "Prompt must be between 5 and 1000 characters.")]
    [Display(Name = "Question Prompt")]
    public string Prompt { get; set; } = string.Empty;

    [Display(Name = "Question Type")]
    public QuestionType Type { get; set; } = QuestionType.FreeForm;
}