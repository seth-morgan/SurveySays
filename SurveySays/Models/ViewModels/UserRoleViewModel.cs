namespace SurveySays.Models.ViewModels;

/// <summary>
/// Describes one Identity user and every role currently assigned to that user.
/// </summary>
public class UserRoleViewModel
{
    /// <summary>
    /// Gets or sets the user's display name. In this application, the Identity
    /// user name is the user's email address.
    /// </summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the role names assigned to the user. The collection is empty
    /// when the user has not been assigned a role.
    /// </summary>
    public IReadOnlyList<string> Roles { get; set; } = [];
}
