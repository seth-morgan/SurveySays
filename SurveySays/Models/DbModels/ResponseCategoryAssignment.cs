using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SurveySays.Models.DbModels;

[Index(nameof(ResponseId), IsUnique = true)]
public class ResponseCategoryAssignment
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int ResponseId { get; set; }

    [ForeignKey(nameof(ResponseId))]
    public Response Response { get; set; } = null!;

    [Required]
    public int CanonicalCategoryId { get; set; }

    [ForeignKey(nameof(CanonicalCategoryId))]
    public CanonicalCategory CanonicalCategory { get; set; } = null!;

    [Required]
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
}