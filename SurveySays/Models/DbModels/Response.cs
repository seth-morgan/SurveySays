using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SurveySays.Data;

namespace SurveySays.Models.DbModels;

[Index(nameof(QuestionId), nameof(UserId), IsUnique = true)]
public class Response
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int QuestionId { get; set; }

    [ForeignKey(nameof(QuestionId))]
    public Question Question { get; set; } = null!;

    [Required]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey(nameof(UserId))]
    public ApplicationUser User { get; set; } = null!;

    [Required]
    [StringLength(1000, ErrorMessage = "Answer cannot exceed 1000 characters.")]
    [Display(Name = "Answer")]
    public string AnswerText { get; set; } = string.Empty;

    [Required]
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ResponseCategoryAssignment? CategoryAssignment { get; set; }
}