namespace SurveySays.Models.ViewModels;

public class CategorizationDashboardViewModel
{
    public List<QuestionCategorizationMetricsViewModel> Questions { get; set; } = new();
}

public class QuestionCategorizationMetricsViewModel
{
    public int QuestionId { get; set; }
    public string Prompt { get; set; } = string.Empty;
    public int TotalResponsesCount { get; set; }
    public int CanonicalCategoriesCount { get; set; }
    public int CategorizedResponsesCount { get; set; }

    public int UncategorizedResponsesCount => TotalResponsesCount - CategorizedResponsesCount;
}