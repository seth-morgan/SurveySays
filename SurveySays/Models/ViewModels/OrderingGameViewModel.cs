namespace SurveySays.Models.ViewModels;

public enum OrderingGameState
{
    Unavailable,
    Playable,
    Completed
}

public class OrderingGameViewModel
{
    public OrderingGameState State { get; set; } = OrderingGameState.Unavailable;

    public int QuestionId { get; set; }
    public string QuestionText { get; set; } = string.Empty;

    public List<CategoryOptionViewModel> ShuffledCategories { get; set; } = new();

    public int Score { get; set; }
    public DateTime CompletedAtUtc { get; set; }
    public List<ResultRowViewModel> ComparisonRows { get; set; } = new();
}

public class CategoryOptionViewModel
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
}

public class ResultRowViewModel
{
    public int Rank { get; set; }
    public string GuessedCategoryName { get; set; } = string.Empty;
    public string ActualCategoryName { get; set; } = string.Empty;
    public bool IsMatch { get; set; }
}