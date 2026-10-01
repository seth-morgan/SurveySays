using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SurveySays.Data;
using SurveySays.Mappings;
using SurveySays.Models.ViewModels;
namespace SurveySays.Controllers;

[Authorize(Roles = "User, Admin")]
public class QuestionsController : Controller
{
    private readonly ApplicationDbContext dbContext;
    private readonly UserManager<ApplicationUser> userManager;

    public QuestionsController(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager)
    {
        this.dbContext = dbContext;
        this.userManager = userManager;
    }

    /// <summary>
    /// Displays the users authored questions
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var currentUserId = userManager.GetUserId(User);
        if (currentUserId == null)
        {
            return Unauthorized();
        }

        var questions = await dbContext.Questions
            .AsNoTracking()
            .Where(q => q.AuthorId == currentUserId)
            .OrderByDescending(q => q.UpdatedAtUtc)
            .ToListAsync();

        return View(questions.Select(q => q.ToListItemViewModel()).ToList());
    }

    /// <summary>
    /// Displays the create question form
    /// </summary>
    [HttpGet]
    public IActionResult Create()
    {
        return View(new QuestionInputViewModel());
    }

    /// <summary>
    /// Processes a new submission, sets time stamps.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(QuestionInputViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userId = userManager.GetUserId(User);
        if (userId is null) return Challenge();

        var question = model.ToEntity(userId);
        dbContext.Questions.Add(question);

        model.ApplyTo(question);
        dbContext.Questions.Add(question);
        await dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var question = await dbContext.Questions.FindAsync(id);
        if (question == null)
        {
            return NotFound();
        }

        // Regular users can only edit their own unapproved questions; Admins can edit anything
        if (!User.IsInRole("Admin") && (question.AuthorId != userManager.GetUserId(User) || question.Status == QuestionStatus.Approved))
        {
            return Forbid();
        }

        return View(question.ToInputViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, QuestionInputViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        var question = await dbContext.Questions.FindAsync(id);
        if (question == null)
        {
            return NotFound();
        }

        if (!User.IsInRole("Admin") && (question.AuthorId != userManager.GetUserId(User) || question.Status == QuestionStatus.Approved))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.ApplyTo(question);
        question.UpdatedAtUtc = DateTime.UtcNow;

        await dbContext.SaveChangesAsync();

        if (User.IsInRole("Admin"))
        {
            return RedirectToAction("Questions", "Admin");
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitForApproval(int id)
    {
        var question = await dbContext.Questions.FindAsync(id);

        if (question is not null && question.AuthorId == userManager.GetUserId(User))
        {
            question.Status = QuestionStatus.PendingApproval;
            question.UpdatedAtUtc = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null) return Challenge();

        var question = await dbContext.Questions
            .SingleOrDefaultAsync(q => q.Id == id && q.AuthorId == userId && q.Status == QuestionStatus.Draft);

        if (question is not null)
        {
           dbContext.Questions.Remove(question);
            await dbContext.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}