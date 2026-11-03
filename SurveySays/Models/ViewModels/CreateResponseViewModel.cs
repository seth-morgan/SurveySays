using System.ComponentModel.DataAnnotations;

namespace SurveySays.Models.ViewModels;

public class CreateResponseViewModel
{
    public int QuestionId { get; set; }

    public string Prompt { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please provide an answer before submitting.")]
    [StringLength(1000, ErrorMessage = "Answer cannot exceed 1000 characters.")]
    [Display(Name = "Your Answer")]
    public string AnswerText { get; set; } = string.Empty;
}