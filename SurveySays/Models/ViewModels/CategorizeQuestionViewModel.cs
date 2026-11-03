using System.ComponentModel.DataAnnotations;

namespace SurveySays.Models.ViewModels;

// This class is used for AI assist categorization, so thats why it has categories responses and instructions.
public class CategorizeQuestionViewModel
{
    public int QuestionId { get; set; }

    public string Prompt { get; set; } = string.Empty;

    public List<string> ExistingCategories { get; set; } = new();

    public List<UncategorizedAnswerDto> UncategorizedResponses { get; set; } = new();

    [Display(Name = "Custom AI Instructions (Optional)")]
    [StringLength(500, ErrorMessage = "Instructions cannot exceed 500 characters.")]
    public string? AdminInstructions { get; set; }
}

public class UncategorizedAnswerDto
{
    public int ResponseId { get; set; }
    public string AnswerText { get; set; } = string.Empty;
}