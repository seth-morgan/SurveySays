namespace SurveySays.Models.ViewModels;

/// <summary>
/// Supplies the administration database dashboard with the current Identity
/// users and the roles assigned to each user.
/// </summary>
public class AdminDashboardViewModel
{
    /// <summary>
    /// Gets or sets the users that currently exist in the database, ordered by
    /// user name for predictable display on the dashboard.
    /// </summary>
    public IReadOnlyList<UserRoleViewModel> Users { get; set; } = [];
}
