using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SurveySays.Data;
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
}