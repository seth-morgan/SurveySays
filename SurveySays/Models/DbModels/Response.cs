using Microsoft.AspNetCore.Identity;
using SurveySays.Data;

namespace SurveySays.Models.DbModels;

public class Response
{
    public int Id { get; set; }

    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public string AnswerText { get; set; } = string.Empty;

}