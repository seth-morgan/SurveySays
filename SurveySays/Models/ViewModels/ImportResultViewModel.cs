namespace SurveySays.Models.ViewModels;

/// <summary>
/// Supplies the upload page with a concise summary of the most recent JSON
/// import, including records whose email addresses did not match an Identity user.
/// </summary>
public class ImportResultViewModel
{
    /// <summary>Gets or sets how many rows were present in the uploaded file.</summary>
    public int RecordsRead { get; set; }

    /// <summary>Gets or sets how many demographic profiles were added or updated.</summary>
    public int ProfilesSaved { get; set; }

    /// <summary>Gets or sets the emails for rows that could not be connected to an Identity user.</summary>
    public IReadOnlyList<string> MissedRecords { get; set; } = [];
}
