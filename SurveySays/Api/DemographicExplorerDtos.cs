using SurveySays.Models.DbModels;

namespace SurveySays.Api;

// Query-string filter binder
public class DemographicFilterQuery
{
    public string? Country { get; set; }
    public string? AgeRange { get; set; } // "Under18", "Age18To24", "Age25To34", "Age35To44", "Age45Plus"
    public EducationLevel? Education { get; set; }
    public HairColor? HairColor { get; set; }
    public Gender? Gender { get; set; }
    public CommunityType? CommunityType { get; set; }
    public bool? CurrentStudent { get; set; }
    public OpSystem? UserOS { get; set; }
    public bool? Gamer { get; set; }
}

// Chart.js-ready response shapes
public record ChartSeriesDto(
    string Title,
    int TotalMatchingUsers,
    int SuppressionThreshold,
    bool IsPopulationSuppressed,
    List<ChartBucketDto> Buckets
);

public record ChartBucketDto(
    string Label,
    int? Count,
    bool IsSuppressed
);

// Dropdown metadata for approved questions
public record ApprovedQuestionOptionDto(
    int Id,
    string Prompt
);