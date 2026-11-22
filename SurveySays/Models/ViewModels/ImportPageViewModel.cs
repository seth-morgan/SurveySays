namespace SurveySays.Models.ViewModels;

/// <summary>
/// Supplies the import page with an optional import result and the current
/// demographic-record count for every Identity user.
/// </summary>
public class ImportPageViewModel
{
    /// <summary>Gets or sets the summary for the import that just completed.</summary>
    public ImportResultViewModel? ImportResult { get; set; }

    /// <summary>Gets or sets users and their demographic-record counts, ordered by email address.</summary>
    public IReadOnlyList<UserDemographicCountViewModel> Users { get; set; } = [];
}

/// <summary>
/// Represents one Identity user's email address and the number of demographic
/// records currently connected to that user.
/// </summary>
public class UserDemographicCountViewModel
{
    /// <summary>Gets or sets the email address displayed for the Identity user.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets how many demographic records are associated with this user.</summary>
    public int DemographicRecordsSupplied { get; set; }
}
