using Microsoft.AspNetCore.Identity;

namespace SurveySays.Models.DbModels;

public class Response
{
    public int Id { get; set; }

    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public IdentityUser User { get; set; } = null!;

    public string AnswerText { get; set; } = string.Empty;
}