using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SurveySays.Models;

namespace SurveySays.Controllers;

[Authorize]
public class SpinAndSpellController : Controller
{
	[HttpGet]
	public IActionResult Unstyled()
    {
        return View();
    }

	[HttpGet]
	public IActionResult Styled()
    {
        return View();
    }

	[HttpGet]
	public IActionResult Responsive()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
