using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SurveySays.Data;
using SurveySays.Models.DbModels;
using SurveySays.Models.ViewModels;

namespace SurveySays.Controllers;

[Authorize]
public class ResponsesController : Controller
{
    private readonly ApplicationDbContext dbContext;
    private readonly UserManager<ApplicationUser> userManager;

    public ResponsesController( ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager)
    {
        this.dbContext = dbContext;
        this.userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var currentUserId = userManager.GetUserId(User);
        if (currentUserId == null)
        {
            return Unauthorized();
        }

        // Get unanswered APPROVED questions
        var unansweredQuestions = await dbContext.Questions
            .Where(q => q.Status == QuestionStatus.Approved)
            .Where(q => !dbContext.Responses.Any(r => r.QuestionId == q.Id && r.UserId == currentUserId))
            .OrderBy(q => q.Prompt)
            .Select(q => new ResponseIndexViewModel
            {
                QuestionId = q.Id,
                Prompt = q.Prompt
            })
            .ToListAsync();

        return View(unansweredQuestions);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int questionId)
    {
        var currentUserId = userManager.GetUserId(User);
        if (currentUserId == null)
        {
            return Unauthorized();
        }

        // Verify the question exists and is approved
        var question = await dbContext.Questions
            .FirstOrDefaultAsync(q => q.Id == questionId && q.Status == QuestionStatus.Approved);

        if (question == null)
        {
            return NotFound();
        }

        // Prevent answering if already submitted
        bool alreadyAnswered = await dbContext.Responses
            .AnyAsync(r => r.QuestionId == questionId && r.UserId == currentUserId);

        if (alreadyAnswered)
        {
            TempData["InfoMessage"] = "You have already submitted an answer to this question.";
            return RedirectToAction(nameof(Index));
        }

        var viewModel = new CreateResponseViewModel
        {
            QuestionId = question.Id,
            Prompt = question.Prompt
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateResponseViewModel model)
    {
        var currentUserId = userManager.GetUserId(User);
        if (currentUserId == null)
        {
            return Unauthorized();
        }

        // Verify question exists and is approved
        var question = await dbContext.Questions
            .FirstOrDefaultAsync(q => q.Id == model.QuestionId && q.Status == QuestionStatus.Approved);

        if (question == null)
        {
            return NotFound();
        }

        // prevent multiple submissions from same user
        bool alreadyAnswered = await dbContext.Responses
            .AnyAsync(r => r.QuestionId == model.QuestionId && r.UserId == currentUserId);

        if (alreadyAnswered)
        {
            ModelState.AddModelError(string.Empty, "You have already answered this question.");
        }

        if (!ModelState.IsValid)
        {
            model.Prompt = question.Prompt;
            return View(model);
        }

        // 3. Save new response
        var response = new Response
        {
            QuestionId = model.QuestionId,
            UserId = currentUserId,
            AnswerText = model.AnswerText.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        dbContext.Responses.Add(response);
        await dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}