namespace SurveySays.Services;

public class CategorizationResultDto
{
    public List<ProposedCategoryDto> Categories { get; set; } = new();
    public List<int> UnassignedResponseIds { get; set; } = new();
    public string RawJson { get; set; } = string.Empty;
}

public class ProposedCategoryDto
{
    public string CategoryName { get; set; } = string.Empty;
    public bool IsNew { get; set; }
    public List<int> AssignedResponseIds { get; set; } = new();
}

public class CachedCategorizationProposal
{
    public Guid ProposalId { get; set; }
    public int QuestionId { get; set; }
    public string QuestionPrompt { get; set; } = string.Empty;
    public List<ProposedCategoryDto> Categories { get; set; } = new();
    public List<int> UnassignedResponseIds { get; set; } = new();
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string RawJsonResponse { get; set; } = string.Empty;
}

internal sealed class GroqCategoryNamesProposal
{
    public List<string> Categories { get; set; } = new();
}

internal sealed class GroqAssignmentProposal
{
    public List<GroqSchemaAssignment> Assignments { get; set; } = new();
}

internal sealed record GroqSchemaAssignment(int Id, string Category);
