using SurveySays.Models.DbModels;

namespace SurveySays.Models.ViewModels;

/// <summary>
/// Represents the top-level JSON object selected by the user. Its shape
/// mirrors the <c>demographics</c> array in the supplied class file.
/// </summary>
public class DemographicImportFile
{
    /// <summary>Gets or sets the demographic records to import.</summary>
    public List<DemographicImportRecord> Demographics { get; set; } = [];
}

/// <summary>
/// Represents one JSON record, pairing an email address with demographic
/// answers that will be associated with that user's Identity ID.
/// </summary>
public class DemographicImportRecord
{
    /// <summary>Gets or sets the email address used to find the Identity user.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets the demographic answers belonging to <see cref="Email"/>.</summary>
    public Demographic? Demographic { get; set; }
}
