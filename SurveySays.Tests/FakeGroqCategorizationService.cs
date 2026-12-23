using SurveySays.Services;

namespace SurveySays.Tests;

/// <summary>
/// Stand-in Groq service for host tests. It never writes to the database.
/// </summary>
public sealed class FakeGroqCategorizationService : IGroqCategorizationService
{
    public CategorizationResultDto Result { get; set; } = new();

    public int CallCount { get; private set; }

    public Dictionary<int, string>? LastPendingResponses { get; private set; }

    public Exception? ExceptionToThrow { get; set; }

    /// <summary>
    /// Clears recorded calls so a shared host fixture can reuse this fake.
    /// </summary>
    public void Reset()
    {
        CallCount = 0;
        LastPendingResponses = null;
        ExceptionToThrow = null;
        Result = new CategorizationResultDto();
    }

    /// <summary>
    /// Returns the configured proposal without calling Groq or saving assignments.
    /// </summary>
    public Task<CategorizationResultDto> GenerateCategoriesAsync(
        string questionPrompt,
        List<string> existingCategories,
        Dictionary<int, string> uncategorizedResponses,
        string? adminInstructions = null,
        CancellationToken cancellationToken = default)
    {
        CallCount++;
        LastPendingResponses = uncategorizedResponses;
        if (ExceptionToThrow != null)
        {
            throw ExceptionToThrow;
        }

        return Task.FromResult(Result);
    }
}
