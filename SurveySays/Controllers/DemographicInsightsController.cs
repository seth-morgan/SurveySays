using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SurveySays.Controllers;

[Authorize(Roles = "Admin")]
public class DemographicInsightsController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }
}