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
        if (demographic == null)
        {
            return View(new DemographicViewModel());
        }
        return View(demographic);
    }

    [HttpPost]
    public IActionResult Edit(DemographicViewModel model)
    {
        if (model.BirthYear < 1900 || model.BirthYear > DateTime.Now.Year)
        {
            ModelState.AddModelError(
                nameof(model.BirthYear),
                "Birth year must be between 1900 and the current year."
            );
        }
        if ((model.HadPartTimeJob ?? false) || (model.HadFullTimeJob ?? false))
        {
            if (model.NumberOfYearsWorked < 0 || model.NumberOfYearsWorked > 80)
            {
                ModelState.AddModelError(
                    nameof(model.NumberOfYearsWorked),
                    "Years worked must fall between 0 and 80 years."
                );
            }
        }
        if (!(model.HadPartTimeJob ?? false) && !(model.HadFullTimeJob ?? false))
        {
            if (model.NumberOfYearsWorked != null && model.NumberOfYearsWorked != 0)
            {
                ModelState.AddModelError(
                    nameof(model.NumberOfYearsWorked),
                    "Cannot have any years worked without a job"
                );
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }
        demographic = model;
        return RedirectToAction(nameof(Index));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
