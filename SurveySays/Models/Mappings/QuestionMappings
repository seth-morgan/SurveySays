using SurveySays.Models.DbModels;
using SurveySays.Models.ViewModels;

namespace SurveySays.Mappings;

public static class QuestionMappings
{
    /// <summary>
    /// Converts a Question database entity to a read-only list item for display.
    /// </summary>
    public static QuestionListItemViewModel ToListItemViewModel(this Question question)
    {
        return new QuestionListItemViewModel
        {
            Id = question.Id,
            Prompt = question.Prompt,
            Type = question.Type,
            Status = question.Status,
            CreatedAtUtc = question.CreatedAtUtc,
            UpdatedAtUtc = question.UpdatedAtUtc,
            RejectionReason = question.RejectionReason,
            RejectionNote = question.RejectionNote
        };
    }

    /// <summary>
    /// Prepares an existing Question entity for user editing in a form.
    /// </summary>
    public static QuestionInputViewModel ToInputViewModel(this Question question)
    {
        return new QuestionInputViewModel
        {
            Id = question.Id,
            Prompt = question.Prompt,
            Type = question.Type
        };
    }

    /// <summary>
    /// Creates a brand new Question entity initialized in Draft status.
    /// </summary>
    public static Question ToEntity(this QuestionInputViewModel viewModel, string authorId)
    {
        return new Question
        {
            Prompt = viewModel.Prompt.Trim(),
            Type = viewModel.Type,
            Status = QuestionStatus.Draft,
            AuthorId = authorId,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Copies validated, user-editable fields into an existing Question entity
    /// while preserving identity, author, status, and reviewer info.
    /// </summary>
    public static void ApplyTo(this QuestionInputViewModel viewModel, Question question)
    {
        question.Prompt = viewModel.Prompt.Trim();
        question.Type = viewModel.Type;
        question.UpdatedAtUtc = DateTime.UtcNow;
    }
}