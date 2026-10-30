using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SurveySays.Models.DbModels;

[Index(nameof(QuestionId), nameof(Name), IsUnique = true)]
public class CanonicalCategory
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int QuestionId { get; set; }

    [ForeignKey(nameof(QuestionId))]
    public Question Question { get; set; } = null!;

    [Required]
    [StringLength(100, ErrorMessage = "Category name cannot exceed 100 characters.")]
    [Display(Name = "Category Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    // Navigation property: one category can be linked to many responses
    public ICollection<ResponseCategoryAssignment> Assignments { get; set; } = new List<ResponseCategoryAssignment>();
}