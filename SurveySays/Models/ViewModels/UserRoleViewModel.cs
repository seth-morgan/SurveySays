namespace SurveySays.Models.ViewModels;

/// <summary>
/// Describes one Identity user and every role currently assigned to that user.
/// </summary>
public class UserRoleViewModel
{
    public string UserName { get; set; } = string.Empty;
    public IReadOnlyList<string> Roles { get; set; } = [];
}
