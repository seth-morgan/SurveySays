using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SurveySays.Data;
using SurveySays.Models;
using SurveySays.Models.DbModels;
using SurveySays.Models.ViewModels;

namespace SurveySays.Controllers;

/// <summary>
/// Provides the small teaching example for selecting a JSON file and importing
/// its demographic rows after matching each row to an Identity user by email.
/// </summary>
[Authorize(Roles = "Admin")]
public class DemographicImportController(ApplicationDbContext context) : Controller
{
    private const long MaximumUploadSize = 1_000_000;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Displays the empty file-selection form before the user has uploaded a
    /// demographic JSON file.
    /// </summary>
    /// <returns>The JSON upload page.</returns>
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await CreatePageViewModelAsync(ReadImportResult()));
    }

    /// <summary>
    /// Reads an uploaded demographic JSON file, finds the Identity user for each
    /// email address, and saves that record with the user's actual Identity ID.
    /// Rows without a matching user do not stop the import; their emails appear
    /// in the returned result.
    /// </summary>
    /// <param name="demographicFile">The JSON file selected in the browser.</param>
    /// <returns>The upload page with validation feedback, or a redirect to the upload page after a successful import.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaximumUploadSize)]
    public async Task<IActionResult> Import(IFormFile? demographicFile)
    {
        if (demographicFile is null || demographicFile.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Choose a non-empty JSON file.");
            return View("Index", await CreatePageViewModelAsync());
        }

        // Simulate a long processing process so the upload spinner is visible.
        await Task.Delay(TimeSpan.FromSeconds(1), HttpContext.RequestAborted);

        DemographicImportFile? importFile;
        try
        {
            await using var stream = demographicFile.OpenReadStream();
            importFile = await JsonSerializer.DeserializeAsync<DemographicImportFile>(stream, JsonOptions, HttpContext.RequestAborted);
        }
        catch (JsonException)
        {
            ModelState.AddModelError(string.Empty, "The selected file is not valid demographic JSON.");
            return View("Index", await CreatePageViewModelAsync());
        }

        if (importFile?.Demographics is null)
        {
            ModelState.AddModelError(string.Empty, "The JSON file must contain a demographics array.");
            return View("Index", await CreatePageViewModelAsync());
        }

        var usersByEmail = (await context.Users
            .Where(user => user.Email != null)
            .ToListAsync(HttpContext.RequestAborted))
            .ToDictionary(user => user.Email!, StringComparer.OrdinalIgnoreCase);
        var profilesByUserId = (await context.Demographics
            .ToListAsync(HttpContext.RequestAborted))
            .ToDictionary(profile => profile.ApplicationUserId);
        var missedRecords = new List<string>();
        var profilesSaved = 0;

        foreach (var record in importFile.Demographics)
        {
            if (record.Demographic is null || string.IsNullOrWhiteSpace(record.Email))
            {
                missedRecords.Add("A record with no usable email address");
                continue;
            }

            var email = record.Email.Trim();
            if (!usersByEmail.TryGetValue(email, out var user))
            {
                missedRecords.Add(email);
                continue;
            }

            if (!profilesByUserId.TryGetValue(user.Id, out var savedProfile))
            {
                savedProfile = new Demographic { ApplicationUserId = user.Id };
                context.Demographics.Add(savedProfile);
                profilesByUserId[user.Id] = savedProfile;
            }

            savedProfile.CopyValuesFrom(record.Demographic);
            profilesSaved++;
        }

        await context.SaveChangesAsync(HttpContext.RequestAborted);
        TempData["ImportResult"] = JsonSerializer.Serialize(new ImportResultViewModel
        {
            RecordsRead = importFile.Demographics.Count,
            ProfilesSaved = profilesSaved,
            MissedRecords = missedRecords
        }, JsonOptions);
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Deletes all imported demographic records so the same file can be used
    /// again for a classroom demonstration. Identity users remain available
    /// because they are needed to match records during the next import.
    /// </summary>
    /// <returns>A redirect to the empty import page with a cleanup confirmation.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClearDemographics()
    {
        var deletedRecordCount = await context.Demographics.ExecuteDeleteAsync(HttpContext.RequestAborted);
        TempData["StatusMessage"] = $"Deleted {deletedRecordCount} demographic record(s). Identity users were kept for the next import.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Builds the model required by the import page, including the count of
    /// demographic rows associated with every existing Identity user.
    /// </summary>
    /// <param name="importResult">The optional summary to show after a completed import.</param>
    /// <returns>A model ready for rendering the import page.</returns>
    private async Task<ImportPageViewModel> CreatePageViewModelAsync(ImportResultViewModel? importResult = null)
    {
        var users = await context.Users
            .AsNoTracking()
            .OrderBy(user => user.Email)
            .Select(user => new UserDemographicCountViewModel
            {
                Email = user.Email ?? user.UserName ?? "Unknown user",
                DemographicRecordsSupplied = context.Demographics.Count(profile => profile.ApplicationUserId == user.Id)
            })
            .ToListAsync(HttpContext.RequestAborted);

        return new ImportPageViewModel
        {
            ImportResult = importResult,
            Users = users
        };
    }

    /// <summary>
    /// Reads the one-time import summary stored before the redirect that follows
    /// a successful file submission. An invalid temporary value is ignored so
    /// the regular import page remains available.
    /// </summary>
    /// <returns>The import summary to display, or <see langword="null"/> when no valid summary is available.</returns>
    private ImportResultViewModel? ReadImportResult()
    {
        if (TempData["ImportResult"] is not string serializedResult)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ImportResultViewModel>(serializedResult, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Displays the default privacy page provided by the MVC template.
    /// </summary>
    /// <returns>The privacy page.</returns>
    public IActionResult Privacy()
    {
        return View();
    }

    /// <summary>
    /// Displays the standard error page with a trace identifier for diagnostics.
    /// </summary>
    /// <returns>The error page.</returns>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
