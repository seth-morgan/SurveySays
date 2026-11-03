using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SurveySays.Services;

public interface IGroqCategorizationService
{
    Task<CategorizationResultDto> GenerateCategoriesAsync(
        string questionPrompt,
        List<string> existingCategories,
        Dictionary<int, string> uncategorizedResponses,
        string? adminInstructions = null,
        CancellationToken cancellationToken = default);
}

public class GroqCategorizationService : IGroqCategorizationService
{
    private const string Model = "llama-3.3-70b-versatile";
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public GroqCategorizationService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _apiKey = configuration["Groq:ApiKey"] ?? string.Empty;
    }

    public async Task<CategorizationResultDto> GenerateCategoriesAsync(
        string questionPrompt,
        List<string> existingCategories,
        Dictionary<int, string> uncategorizedResponses,
        string? adminInstructions = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            throw new InvalidOperationException("Groq is not configured. Set Groq:ApiKey in User Secrets or AppSettings.");
        }

        // 1. Build prompt using the professor's layout (with optional admin guidance integrated)
        var instructionsSection = string.IsNullOrWhiteSpace(adminInstructions)
            ? string.Empty
            : $"\nSpecial instructions:\n{adminInstructions}\n";

        var prompt = $"""
Categorize these free-form survey responses.

Question:
{questionPrompt}
{instructionsSection}
Existing categories:
{string.Join("\n", existingCategories.Select(c => $"- {c}"))}

Responses (database ID: response text):
{string.Join("\n", uncategorizedResponses.Select(r => $"{r.Key}: {r.Value}"))}

Return one JSON object with newCategories and assignments. Each assignment must have id and category properties.
""";

        // 2. Build request using the professor's strict json_schema layout
        var requestBody = new
        {
            model = Model,
            temperature = 0,
            max_completion_tokens = 2048,
            response_format = new
            {
                type = "json_schema",
                json_schema = new
                {
                    name = "categorization_proposal",
                    schema = new
                    {
                        type = "object",
                        properties = new
                        {
                            newCategories = new
                            {
                                type = "array",
                                items = new { type = "string" }
                            },
                            assignments = new
                            {
                                type = "array",
                                items = new
                                {
                                    type = "object",
                                    properties = new
                                    {
                                        id = new { type = "integer" },
                                        category = new { type = "string" }
                                    },
                                    required = new[] { "id", "category" },
                                    additionalProperties = false
                                }
                            }
                        },
                        required = new[] { "newCategories", "assignments" },
                        additionalProperties = false
                    }
                }
            },
            messages = new[]
            {
                new { role = "user", content = prompt }
            }
        };

        var responseText = "No response was received from Groq.";

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions")
            {
                Content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            responseText = await response.Content.ReadAsStringAsync(cancellationToken);
            response.EnsureSuccessStatusCode();

            using var document = JsonDocument.Parse(responseText);
            var content = document.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            var rawProposal = JsonSerializer.Deserialize<GroqSchemaProposal>(
                content ?? string.Empty,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? throw new InvalidOperationException("Groq returned an empty proposal.");

            // 3. Convert professor's schema output into your existing CategorizationResultDto
            var existingSet = new HashSet<string>(existingCategories, StringComparer.OrdinalIgnoreCase);
            var newCategorySet = new HashSet<string>(rawProposal.NewCategories, StringComparer.OrdinalIgnoreCase);

            var groupedAssignments = rawProposal.Assignments
                .Where(a => uncategorizedResponses.ContainsKey(a.Id)) // discard hallucinations
                .GroupBy(a => a.Category.Trim(), StringComparer.OrdinalIgnoreCase);

            var result = new CategorizationResultDto();

            foreach (var group in groupedAssignments)
            {
                string categoryName = group.Key;
                bool isNew = !existingSet.Contains(categoryName);

                result.Categories.Add(new ProposedCategoryDto
                {
                    CategoryName = categoryName,
                    IsNew = isNew,
                    AssignedResponseIds = group.Select(g => g.Id).Distinct().ToList()
                });
            }

            return result;
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException($"Groq categorization failed. Response data:\n{responseText}", exception);
        }
    }
}