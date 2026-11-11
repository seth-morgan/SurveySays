namespace SurveySays.Models.DbModels;

public class CanonicalCategory
{
    public int Id { get; set; }

    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
}