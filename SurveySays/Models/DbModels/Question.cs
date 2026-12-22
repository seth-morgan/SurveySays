using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using SurveySays.Data;

public enum QuestionType
{
    MultipleChoice,
    FreeForm,
    TrueFalse,
    SelectAllThatApply
}

public enum QuestionStatus
{
    Draft,
    PendingApproval,
    Approved,
    Rejected
}

public enum RejectionReason
{
    Inappropriate,
    TooComplex,
    AlreadyInSystem,
    Unclear,
    Biased,
    Other
}

public class Question
{
    public int Id { get; set; }

    [Required]
    [MaxLength(1000)]
    public string Prompt { get; set; } = string.Empty;

    public QuestionType Type { get; set; } = QuestionType.FreeForm;

    public QuestionStatus Status { get; set; } = QuestionStatus.Draft;

    // --- Author Relationship (Required 1-to-Many) ---
    [Required]
    [ForeignKey(nameof(Author))]
    public string AuthorId { get; set; } = string.Empty;

    public ApplicationUser Author { get; set; } = null!;

    // --- Reviewer Relationship (Optional / Nullable) ---
    [ForeignKey(nameof(Reviewer))]
    public string? ReviewerId { get; set; }

    public ApplicationUser? Reviewer { get; set; }

    // --- Rejection Details (Nullable) ---
    public RejectionReason? RejectionReason { get; set; }

    [MaxLength(1000)]
    public string? RejectionNote { get; set; }

    // --- Timestamps ---
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? ReviewedAtUtc { get; set; }

    public bool IsOrderingGameActive { get; set; }

    public bool IsFamilyFeudActive { get; set; }
}