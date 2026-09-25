using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SurveySays.Models;

namespace SurveySays.Controllers;

[Authorize(Roles = "student, Admin")]
public class EncyclopediaController : Controller
{
    public IActionResult RequestFlow()
    {
        return View();
    }

    public IActionResult FormProcessing()
    {
        return View();
    }

    public IActionResult WebRequest()
    {
        return View();
    }

    public IActionResult DevToDeployment()
    {
        return View();
    }

    public IActionResult AuthorizationAuthentication()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
