using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SurveySays.Data;
using SurveySays.Mappings;
using SurveySays.Models.DbModels;

namespace SurveySays.Controllers;

/// <summary>
/// Displays and updates demographic information. Regular users are restricted
/// to their own record, while administrators can view any user's record.
/// </summary>
[Authorize]
public class DemographicsController : Controller
{
    private readonly ApplicationDbContext context;
    private readonly UserManager<ApplicationUser> userManager;

    public DemographicsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        this.context = context;
        this.userManager = userManager;
    }

    /// <summary>
    /// Displays demographic details. Regular users see their own record.
    /// Admins can pass an optional userId to inspect any user's demographic record.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(string? userId)
    {
        var currentUserId = userManager.GetUserId(User);

        if (currentUserId is null)
        {
            return Challenge();
        }

        // Target record ID defaults to current user
        var targetUserId = currentUserId;

        // If an admin requests someone else's record, allow it; otherwise forbid
        if (!string.IsNullOrEmpty(userId) && userId != currentUserId)
        {
            if (!User.IsInRole("Admin"))
            {
                return Forbid();
            }

            targetUserId = userId;
        }

        var demographic = await context.Demographics
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.ApplicationUserId == targetUserId);

        return View(demographic?.ToViewModel());
    }

    /// <summary>
    /// Displays a form for creating or editing the demographic record owned by
    /// the current user.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var userId = userManager.GetUserId(User);

        if (userId is null)
        {
            return Challenge();
        }

        var demographic = await context.Demographics
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.ApplicationUserId == userId);

        return View(demographic?.ToViewModel() ?? new DemographicViewModel());
    }

    /// <summary>
    /// Validates the submitted values and creates or updates only the demographic
    /// record owned by the current user.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(DemographicViewModel demographicViewModel)
    {
        if (!ModelState.IsValid)
        {
            return View(demographicViewModel);
        }

        var userId = userManager.GetUserId(User);

        if (userId is null)
        {
            return Challenge();
        }

        var demographic = await context.Demographics
            .SingleOrDefaultAsync(item => item.ApplicationUserId == userId);

        if (demographic is null)
        {
            demographic = new Demographic
            {
                ApplicationUserId = userId
            };

            context.Demographics.Add(demographic);
        }

        demographicViewModel.ApplyTo(demographic);
        await context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}