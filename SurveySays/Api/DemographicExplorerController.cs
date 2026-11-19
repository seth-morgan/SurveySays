using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SurveySays.Data;
using SurveySays.Models.DbModels;

namespace SurveySays.Api;

[ApiController]
[Route("api/v1/demographic-explorer")]
[Authorize(Roles = "Admin")]
public class DemographicExplorerController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private const int MinGroupSize = 5;

    public DemographicExplorerController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("ping")]
    public IActionResult Ping() => Ok(new { status = "ok", user = User.Identity?.Name });

    private static readonly HashSet<string> ValidAgeRanges = new(StringComparer.OrdinalIgnoreCase)
    {
        "Under18", "Age18To24", "Age25To34", "Age35To44", "Age45Plus"
    };

    private IQueryable<Demographic> BuildFilteredDemographics(DemographicFilterQuery filter)
    {
        var query = _context.Demographics.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Country))
        {
            string normalizedCountry = filter.Country.Trim().ToLower();
            query = query.Where(d => d.Country.ToLower() == normalizedCountry);
        }

        if (filter.Education.HasValue)
            query = query.Where(d => d.HighestEducation == filter.Education.Value);

        if (filter.HairColor.HasValue)
            query = query.Where(d => d.YourHairColor == filter.HairColor.Value);

        if (filter.Gender.HasValue)
            query = query.Where(d => d.Gender == filter.Gender.Value);

        if (filter.CommunityType.HasValue)
            query = query.Where(d => d.CommunityType == filter.CommunityType.Value);

        if (filter.CurrentStudent.HasValue)
            query = query.Where(d => d.CurrentStudent == filter.CurrentStudent.Value);

        if (filter.UserOS.HasValue)
            query = query.Where(d => d.UserOS == filter.UserOS.Value);

        if (filter.Gamer.HasValue)
            query = query.Where(d => d.Gamer == filter.Gamer.Value);

        if (!string.IsNullOrWhiteSpace(filter.AgeRange))
        {
            int currentYear = DateTime.UtcNow.Year;
            query = filter.AgeRange.ToLowerInvariant() switch
            {
                "under18"   => query.Where(d => d.BirthYear.HasValue && (currentYear - d.BirthYear.Value) < 18),
                "age18to24" => query.Where(d => d.BirthYear.HasValue && (currentYear - d.BirthYear.Value) >= 18 && (currentYear - d.BirthYear.Value) <= 24),
                "age25to34" => query.Where(d => d.BirthYear.HasValue && (currentYear - d.BirthYear.Value) >= 25 && (currentYear - d.BirthYear.Value) <= 34),
                "age35to44" => query.Where(d => d.BirthYear.HasValue && (currentYear - d.BirthYear.Value) >= 35 && (currentYear - d.BirthYear.Value) <= 44),
                "age45plus" => query.Where(d => d.BirthYear.HasValue && (currentYear - d.BirthYear.Value) >= 45),
                _           => query
            };
        }

        return query;
    }

    private static readonly HashSet<string> ValidGroupByFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "country", "ageRange", "education", "hairColor", "gender",
        "communityType", "currentStudent", "userOS", "gamer"
    };

    [HttpGet("demographics")]
    public async Task<ActionResult<ChartSeriesDto>> GetDemographics(
        [FromQuery] string groupBy,
        [FromQuery] bool includeSmallGroups = false,
        [FromQuery] DemographicFilterQuery? filter = null)
    {
        if (string.IsNullOrWhiteSpace(groupBy) || !ValidGroupByFields.Contains(groupBy))
            return BadRequest(new { error = $"Unsupported groupBy field: '{groupBy}'." });

        filter ??= new DemographicFilterQuery();

        if (!string.IsNullOrWhiteSpace(filter.AgeRange) && !ValidAgeRanges.Contains(filter.AgeRange))
            return BadRequest(new { error = $"Invalid ageRange: '{filter.AgeRange}'." });

        var filtered = BuildFilteredDemographics(filter);
        int totalUsers = await filtered.CountAsync();

        if (totalUsers > 0 && totalUsers < MinGroupSize)
        {
            return Ok(new ChartSeriesDto(
                Title: $"Users by {groupBy}",
                TotalMatchingUsers: 0,
                SuppressionThreshold: MinGroupSize,
                IsPopulationSuppressed: true,
                Buckets: new List<ChartBucketDto>()
            ));
        }

        List<(string Label, int Count)> rawBuckets;

        switch (groupBy.ToLowerInvariant())
        {
            case "country":
                rawBuckets = (await filtered
                    .GroupBy(d => d.Country)
                    .Select(g => new { Label = g.Key, Count = g.Count() })
                    .ToListAsync())
                    .Select(x => (x.Label, x.Count))
                    .ToList();
                break;

            case "education":
                rawBuckets = (await filtered
                    .GroupBy(d => d.HighestEducation)
                    .Select(g => new { Key = g.Key, Count = g.Count() })
                    .ToListAsync())
                    .Select(x => (x.Key.ToString(), x.Count))
                    .ToList();
                break;

            case "haircolor":
                rawBuckets = (await filtered
                    .GroupBy(d => d.YourHairColor)
                    .Select(g => new { Key = g.Key, Count = g.Count() })
                    .ToListAsync())
                    .Select(x => (x.Key.ToString(), x.Count))
                    .ToList();
                break;

            case "gender":
                rawBuckets = (await filtered
                    .GroupBy(d => d.Gender)
                    .Select(g => new { Key = g.Key, Count = g.Count() })
                    .ToListAsync())
                    .Select(x => (x.Key?.ToString() ?? "Unspecified", x.Count))
                    .ToList();
                break;

            case "communitytype":
                rawBuckets = (await filtered
                    .GroupBy(d => d.CommunityType)
                    .Select(g => new { Key = g.Key, Count = g.Count() })
                    .ToListAsync())
                    .Select(x => (x.Key?.ToString() ?? "Unspecified", x.Count))
                    .ToList();
                break;

            case "useros":
                rawBuckets = (await filtered
                    .GroupBy(d => d.UserOS)
                    .Select(g => new { Key = g.Key, Count = g.Count() })
                    .ToListAsync())
                    .Select(x => (x.Key?.ToString() ?? "Unspecified", x.Count))
                    .ToList();
                break;

            case "currentstudent":
                rawBuckets = (await filtered
                    .GroupBy(d => d.CurrentStudent)
                    .Select(g => new { Key = g.Key, Count = g.Count() })
                    .ToListAsync())
                    .Select(x => (x.Key == true ? "Student" : x.Key == false ? "Non-Student" : "Unspecified", x.Count))
                    .ToList();
                break;

            case "gamer":
                rawBuckets = (await filtered
                    .GroupBy(d => d.Gamer)
                    .Select(g => new { Key = g.Key, Count = g.Count() })
                    .ToListAsync())
                    .Select(x => (x.Key == true ? "Gamer" : x.Key == false ? "Non-Gamer" : "Unspecified", x.Count))
                    .ToList();
                break;

            case "agerange":
                int currentYear = DateTime.UtcNow.Year;
                var yearCounts = await filtered
                    .Where(d => d.BirthYear.HasValue)
                    .GroupBy(d => d.BirthYear!.Value)
                    .Select(g => new { BirthYear = g.Key, Count = g.Count() })
                    .ToListAsync();

                rawBuckets = yearCounts
                    .GroupBy(x => (currentYear - x.BirthYear) switch
                    {
                        < 18 => "Under18",
                        <= 24 => "Age18To24",
                        <= 34 => "Age25To34",
                        <= 44 => "Age35To44",
                        _ => "Age45Plus"
                    })
                    .Select(g => (g.Key, g.Sum(x => x.Count)))
                    .ToList();
                break;

            default:
                return BadRequest(new { error = "Unsupported groupBy field." });
        }

        var buckets = ApplyPrivacySuppression(
            rawBuckets.OrderByDescending(b => b.Count),
            includeSmallGroups
        );

        return Ok(new ChartSeriesDto(
            Title: $"Users by {groupBy}",
            TotalMatchingUsers: totalUsers,
            SuppressionThreshold: MinGroupSize,
            IsPopulationSuppressed: false,
            Buckets: buckets
        ));
    }

    [HttpGet("question-answers")]
    public async Task<ActionResult<ChartSeriesDto>> GetQuestionAnswers(
        [FromQuery] int questionId,
        [FromQuery] bool includeSmallGroups = false,
        [FromQuery] DemographicFilterQuery? filter = null)
    {
        if (questionId <= 0)
            return BadRequest(new { error = "A valid questionId is required." });

        filter ??= new DemographicFilterQuery();

        if (!string.IsNullOrWhiteSpace(filter.AgeRange) && !ValidAgeRanges.Contains(filter.AgeRange))
            return BadRequest(new { error = $"Invalid ageRange: '{filter.AgeRange}'." });

        var question = await _context.Questions
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == questionId && q.Status == QuestionStatus.Approved);

        if (question is null)
            return NotFound(new { error = "Approved question not found." });

        var matchingUserIds = BuildFilteredDemographics(filter).Select(d => d.ApplicationUserId);

        int totalRespondents = await _context.Responses
            .AsNoTracking()
            .Where(r => r.QuestionId == questionId && matchingUserIds.Contains(r.UserId))
            .Select(r => r.UserId)
            .Distinct()
            .CountAsync();

        if (totalRespondents > 0 && totalRespondents < MinGroupSize)
        {
            return Ok(new ChartSeriesDto(
                Title: question.Prompt,
                TotalMatchingUsers: 0,
                SuppressionThreshold: MinGroupSize,
                IsPopulationSuppressed: true,
                Buckets: new List<ChartBucketDto>()
            ));
        }

        var countsByCategoryId = await _context.ResponseCategoryAssignments
            .AsNoTracking()
            .Where(rca => rca.Response.QuestionId == questionId
                    && matchingUserIds.Contains(rca.Response.UserId))
            .GroupBy(rca => rca.CanonicalCategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count);

        var categories = await _context.CanonicalCategories
            .AsNoTracking()
            .Where(c => c.QuestionId == questionId)
            .ToListAsync();

        var rawBuckets = categories
            .Select(c => (Label: c.Name, Count: countsByCategoryId.GetValueOrDefault(c.Id, 0)))
            .OrderByDescending(b => b.Count);

        var buckets = ApplyPrivacySuppression(rawBuckets, includeSmallGroups);

        return Ok(new ChartSeriesDto(
            Title: question.Prompt,
            TotalMatchingUsers: totalRespondents,
            SuppressionThreshold: MinGroupSize,
            IsPopulationSuppressed: false,
            Buckets: buckets
        ));
    }

    [HttpGet("approved-questions")]
    public async Task<ActionResult<List<ApprovedQuestionOptionDto>>> GetApprovedQuestions()
    {
        var questions = await _context.Questions
            .AsNoTracking()
            .Where(q => q.Status == QuestionStatus.Approved
                    && _context.CanonicalCategories.Any(c => c.QuestionId == q.Id))
            .OrderByDescending(q => q.Id)
            .Select(q => new ApprovedQuestionOptionDto(q.Id, q.Prompt))
            .ToListAsync();

        return Ok(questions);
    }

    private static List<ChartBucketDto> ApplyPrivacySuppression(
        IEnumerable<(string Label, int Count)> rawBuckets,
        bool includeSmallGroups)
    {
        var result = new List<ChartBucketDto>();

        foreach (var (label, count) in rawBuckets)
        {
            if (count == 0)
            {
                result.Add(new ChartBucketDto(label, Count: 0, IsSuppressed: false));
            }
            else if (count < MinGroupSize)
            {
                if (includeSmallGroups)
                    result.Add(new ChartBucketDto(label, Count: null, IsSuppressed: true));
            }
            else
            {
                result.Add(new ChartBucketDto(label, Count: count, IsSuppressed: false));
            }
        }

        return result;
    }
}