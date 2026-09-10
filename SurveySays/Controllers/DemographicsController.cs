using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SurveySays.Models;

namespace SurveySays.Controllers;

public class DemographicsController : Controller
{
    private static DemographicViewModel demographic = new();

    [HttpGet]
    public IActionResult Index()
    {
        return View(demographic);
    }

    [HttpGet]
    public IActionResult Edit()
    {
        return View(demographic);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
