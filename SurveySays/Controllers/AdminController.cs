using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SurveySays.Data;
using SurveySays.Models.ViewModels;

namespace SurveySays.Controllers;

/// <summary>
/// Provides database administration tools that are restricted to members of
/// the <c>admin</c> role.
/// </summary>
[Authorize(Roles = "admin")]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> userManager;
    private readonly IServiceProvider services;

    /// <summary>
    /// Creates the controller with the Identity user manager used to read users
    /// and the scoped service provider used by the shared database seed code.
    /// </summary>
    /// <param name="userManager">The Identity manager used to read users and their roles.</param>
    /// <param name="services">The current request's scoped service provider.</param>
    public AdminController(
        UserManager<ApplicationUser> userManager,
        IServiceProvider services)
    {
        this.userManager = userManager;
        this.services = services;
    }

    /// <summary>
    /// Displays the database dashboard with every current user's name and role
    /// assignments.
    /// </summary>
    /// <returns>The database dashboard view populated with current Identity data.</returns>
    [HttpGet]
    public async Task<IActionResult> DatabaseDashboard()
    {
        var users = await userManager.Users
            .OrderBy(user => user.UserName)
            .ToListAsync();

        var displayedUsers = new List<UserRoleViewModel>();

        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);

            displayedUsers.Add(new UserRoleViewModel
            {
                UserName = user.UserName ?? user.Email ?? "Unknown user",
                Roles = roles.OrderBy(role => role).ToList()
            });
        }

        return View(new AdminDashboardViewModel
        {
            Users = displayedUsers
        });
    }

    /// <summary>
    /// Permanently deletes the current database, recreates its schema, and runs
    /// the standard seed routine to restore the application's initial data.
    /// </summary>
    /// <returns>A redirect to the refreshed database dashboard.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecreateDatabase()
    {
        await DbInitializerAndSeeder.RecreateAndSeedAsync(services);

        TempData["StatusMessage"] = "The database was recreated and reseeded successfully.";
        return RedirectToAction(nameof(DatabaseDashboard));
    }
}
