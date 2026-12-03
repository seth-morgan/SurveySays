using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SurveySays.Services;

public class GroqApiException : Exception
{
    public string RawResponse { get; }
    public GroqApiException(string message, string rawResponse, Exception? inner = null) 
        : base(message, inner)
    {
        RawResponse = rawResponse;
    }
}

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
    private const string Model = "openai/gpt-oss-20b";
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

        var cleanCategories = existingCategories
        .Where(c => !string.IsNullOrWhiteSpace(c))
        .Select(c => c.Trim())
        .Distinct()
        .ToList();

        var categoriesBlock = existingCategories != null && existingCategories.Count > 0
            ? string.Join("\n", existingCategories.Select(c => $"- {c.Trim()}"))
            : "None (propose new categories)";

        var cleanResponses = uncategorizedResponses
            .Select(r => $"{r.Key}: {r.Value.Trim()}")
            .ToList();

        var responsesBlock = string.Join("\n", uncategorizedResponses.Select(r => $"{r.Key}: {r.Value.Trim()}"));

        var instructionsSection = string.IsNullOrWhiteSpace(adminInstructions)
            ? string.Empty
            : $"\nAdmin Guidance: {adminInstructions.Trim()}\n";

        var prompt = $"""
        You are a survey categorization assistant. Group the following responses into concise categories.
        Reuse existing categories if appropriate. Assign every response ID.

        Survey Question:
        {questionPrompt.Trim()}
        {instructionsSection}
        Existing Categories:
        {categoriesBlock}

        Responses to Categorize:
        {responsesBlock}

        Respond strictly with valid JSON.
        """;

        var requestBody = new GroqChatRequest
        {
            model = Model,
            temperature = 0.2,
            maxCompletionTokens = 4096,
            responseFormat = new GroqResponseFormat
            {
                type = "json_schema",
                jsonSchema = new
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

            var existingSet = new HashSet<string>(cleanCategories, StringComparer.OrdinalIgnoreCase);
            var groupedAssignments = rawProposal.Assignments
                .Where(a => uncategorizedResponses.ContainsKey(a.Id))
                .GroupBy(a => a.Category.Trim(), StringComparer.OrdinalIgnoreCase);

            var result = new CategorizationResultDto
            {
                RawJson = content ?? string.Empty
            };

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
        catch (HttpRequestException ex)
        {
            throw new GroqApiException($"HTTP error: {ex.Message}", responseText, ex);
        }
        catch (JsonException ex)
        {
            throw new GroqApiException($"JSON parse error: {ex.Message}", responseText, ex);
        }
        catch (Exception ex)
        {
            throw new GroqApiException($"Categorization error: {ex.Message}", responseText, ex);
        }
    }

    private sealed class GroqChatRequest
    {
        public string model { get; init; } = "";
        public double temperature { get; init; }

        [JsonPropertyName("max_completion_tokens")]
        public int maxCompletionTokens { get; init; }

        [JsonPropertyName("response_format")]
        public GroqResponseFormat responseFormat { get; init; } = null!;

        public object messages { get; init; } = null!;
    }

    private sealed class GroqResponseFormat
    {
        public string type { get; init; } = "";

        [JsonPropertyName("json_schema")]
        public object jsonSchema { get; init; } = null!;
    }
}