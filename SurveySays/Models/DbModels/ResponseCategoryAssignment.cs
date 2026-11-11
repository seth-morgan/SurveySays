namespace SurveySays.Models.DbModels;

public class ResponseCategoryAssignment
{
    public int Id { get; set; }

    public int ResponseId { get; set; }
    public Response Response { get; set; } = null!;

    public int CanonicalCategoryId { get; set; }
    public CanonicalCategory CanonicalCategory { get; set; } = null!;
}