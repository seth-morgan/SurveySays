namespace SurveySays.Models.ViewModels;

/// <summary>
/// Supplies the administration database dashboard with the current Identity
/// users and the roles assigned to each user.
/// </summary>
public class AdminDashboardViewModel
{
    public IReadOnlyList<UserRoleViewModel> Users { get; set; } = [];
}
