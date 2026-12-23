namespace SurveySays.Models.ViewModels;

public class ApproveCategorizationViewModel
{
    public Guid ProposalId { get; set; }
    public int QuestionId { get; set; }
    public string QuestionPrompt { get; set; } = string.Empty;
    public List<ProposedCategoryDisplayDto> Categories { get; set; } = new();
    public int UnassignedResponseCount { get; set; }
    public List<AssignedResponseDisplayDto> UnassignedResponses { get; set; } = new();
    public string RawJsonResponse { get; set; } = string.Empty;
}

public class ProposedCategoryDisplayDto
{
    public string CategoryName { get; set; } = string.Empty;
    public bool IsNew { get; set; }
    public List<AssignedResponseDisplayDto> Responses { get; set; } = new();
}

public class AssignedResponseDisplayDto
{
    public int ResponseId { get; set; }
    public string AnswerText { get; set; } = string.Empty;
}