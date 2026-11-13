using SurveySays.Controllers;

namespace SurveySays.Models.ViewModels;

public class AdminOrderingGameViewModel
{
    public ActiveGameStatsViewModel? ActiveGame { get; set; }

    // Unused approved questions with >= 5 categorized answers for the <select> dropdown
    public List<EligibleQuestionOptionViewModel> EligibleQuestions { get; set; } = new();
}

public class ActiveGameStatsViewModel
{
    public int QuestionId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public int AttemptCount { get; set; }
    public double AverageScore { get; set; }
    public List<CategoryCountDto> TopFiveCategories { get; set; } = new();
}

public class EligibleQuestionOptionViewModel
{
    public int QuestionId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public int DistinctCategoryCount { get; set; }
    public List<CategoryCountDto> TopFivePreview { get; set; } = new();
}