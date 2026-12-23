using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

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
    private const string CategoryNamesSchemaName = "category_names";
    private const string AssignmentSchemaName = "category_assignments";
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public GroqCategorizationService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _apiKey = configuration["Groq:ApiKey"] ?? string.Empty;
    }

    /// <summary>
    /// Proposes category names from a bounded sample, then assigns pending answers
    /// in batches against that frozen name list. Answers that fit no frozen name
    /// stay unassigned.
    /// </summary>
    public async Task<CategorizationResultDto> GenerateCategoriesAsync(
        string questionPrompt,
        List<string> existingCategories,
        Dictionary<int, string> uncategorizedResponses,
        string? adminInstructions = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            throw new InvalidOperationException("Groq is not configured. Set Groq:ApiKey in user secrets or the host environment.");
        }

        var pendingOrderedById = uncategorizedResponses
            .OrderBy(response => response.Key)
            .Select(response => new KeyValuePair<int, string>(response.Key, response.Value.Trim()))
            .ToList();

        var existingNames = CleanCategoryNames(existingCategories);
        var sample = CategorizationBatching.SelectPhase1Sample(pendingOrderedById);
        var rawOutputs = new List<string>();

        try
        {
            var proposedNames = await ProposeCategoryNamesAsync(
                questionPrompt,
                existingNames,
                sample,
                adminInstructions,
                rawOutputs,
                cancellationToken);

            var frozenNames = FreezeCategoryNames(existingNames, proposedNames);
            if (frozenNames.Count == 0)
            {
                throw new InvalidOperationException("Groq did not propose any category names.");
            }

            var assignmentsByResponseId = new Dictionary<int, string>();
            foreach (var batch in CategorizationBatching.SplitPhase2Batches(pendingOrderedById))
            {
                var batchAssignments = await AssignBatchAsync(
                    questionPrompt,
                    frozenNames,
                    batch,
                    adminInstructions,
                    rawOutputs,
                    cancellationToken);

                MergeAssignments(assignmentsByResponseId, batchAssignments, frozenNames, batch);
            }

            return BuildResult(pendingOrderedById, existingNames, frozenNames, assignmentsByResponseId, rawOutputs);
        }
        catch (GroqApiException)
        {
            throw;
        }
        catch (HttpRequestException ex)
        {
            throw new GroqApiException($"HTTP error: {ex.Message}", LastRawOutput(rawOutputs), ex);
        }
        catch (JsonException ex)
        {
            throw new GroqApiException($"JSON parse error: {ex.Message}", LastRawOutput(rawOutputs), ex);
        }
        catch (Exception ex)
        {
            throw new GroqApiException($"Categorization error: {ex.Message}", LastRawOutput(rawOutputs), ex);
        }
    }

    private async Task<List<string>> ProposeCategoryNamesAsync(
        string questionPrompt,
        List<string> existingNames,
        List<KeyValuePair<int, string>> sample,
        string? adminInstructions,
        List<string> rawOutputs,
        CancellationToken cancellationToken)
    {
        var categoriesBlock = existingNames.Count > 0
            ? string.Join("\n", existingNames.Select(name => $"- {name}"))
            : "None (propose new categories)";
        var sampleBlock = string.Join("\n", sample.Select(response => $"{response.Key}: {response.Value}"));
        var instructionsSection = FormatAdminInstructions(adminInstructions);

        var prompt = $"""
        You are a survey categorization assistant. Propose concise category names for the sample answers below.
        Reuse existing categories when they fit. Do not assign individual responses.
        Return only category names.

        Survey Question:
        {questionPrompt.Trim()}
        {instructionsSection}
        Existing Categories:
        {categoriesBlock}

        Sample Responses:
        {sampleBlock}

        Respond strictly with valid JSON.
        """;

        var content = await PostChatCompletionAsync(
            prompt,
            CategoryNamesSchemaName,
            CreateCategoryNamesSchema(),
            rawOutputs,
            cancellationToken);

        var proposal = JsonSerializer.Deserialize<GroqCategoryNamesProposal>(content, JsonOptions)
            ?? throw new InvalidOperationException("Groq returned an empty category-name proposal.");

        return CleanCategoryNames(proposal.Categories);
    }

    private async Task<List<GroqSchemaAssignment>> AssignBatchAsync(
        string questionPrompt,
        List<string> frozenNames,
        List<KeyValuePair<int, string>> batch,
        string? adminInstructions,
        List<string> rawOutputs,
        CancellationToken cancellationToken)
    {
        var categoriesBlock = string.Join("\n", frozenNames.Select(name => $"- {name}"));
        var responsesBlock = string.Join("\n", batch.Select(response => $"{response.Key}: {response.Value}"));
        var instructionsSection = FormatAdminInstructions(adminInstructions);

        var prompt = $"""
        You are a survey categorization assistant. Assign each response to exactly one of the allowed category names.
        If a response fits none of the allowed names, omit that response id. Do not invent new category names.

        Survey Question:
        {questionPrompt.Trim()}
        {instructionsSection}
        Allowed Categories:
        {categoriesBlock}

        Responses to Assign:
        {responsesBlock}

        Respond strictly with valid JSON.
        """;

        var content = await PostChatCompletionAsync(
            prompt,
            AssignmentSchemaName,
            CreateAssignmentSchema(),
            rawOutputs,
            cancellationToken);

        var proposal = JsonSerializer.Deserialize<GroqAssignmentProposal>(content, JsonOptions)
            ?? throw new InvalidOperationException("Groq returned an empty assignment proposal.");

        return proposal.Assignments;
    }

    private async Task<string> PostChatCompletionAsync(
        string prompt,
        string schemaName,
        object schema,
        List<string> rawOutputs,
        CancellationToken cancellationToken)
    {
        var requestBody = new
        {
            model = Model,
            temperature = 0.2,
            max_completion_tokens = 4096,
            response_format = new
            {
                type = "json_schema",
                json_schema = new
                {
                    name = schemaName,
                    schema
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
            rawOutputs.Add(responseText);
            response.EnsureSuccessStatusCode();

            using var document = JsonDocument.Parse(responseText);
            var content = document.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(content))
            {
                throw new InvalidOperationException("Groq returned an empty proposal.");
            }

            return content;
        }
        catch (HttpRequestException ex)
        {
            throw new GroqApiException($"HTTP error: {ex.Message}", responseText, ex);
        }
        catch (JsonException ex)
        {
            throw new GroqApiException($"JSON parse error: {ex.Message}", responseText, ex);
        }
        catch (GroqApiException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new GroqApiException($"Categorization error: {ex.Message}", responseText, ex);
        }
    }

    private static CategorizationResultDto BuildResult(
        List<KeyValuePair<int, string>> pendingOrderedById,
        List<string> existingNames,
        List<string> frozenNames,
        Dictionary<int, string> assignmentsByResponseId,
        List<string> rawOutputs)
    {
        var existingSet = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);
        var result = new CategorizationResultDto
        {
            RawJson = FormatRawOutputs(rawOutputs)
        };

        foreach (var frozenName in frozenNames)
        {
            var assignedIds = pendingOrderedById
                .Where(response => assignmentsByResponseId.TryGetValue(response.Key, out var assignedName)
                    && string.Equals(assignedName, frozenName, StringComparison.OrdinalIgnoreCase))
                .Select(response => response.Key)
                .ToList();

            if (assignedIds.Count == 0)
            {
                continue;
            }

            result.Categories.Add(new ProposedCategoryDto
            {
                CategoryName = frozenName,
                IsNew = !existingSet.Contains(frozenName),
                AssignedResponseIds = assignedIds
            });
        }

        result.UnassignedResponseIds = pendingOrderedById
            .Where(response => !assignmentsByResponseId.ContainsKey(response.Key))
            .Select(response => response.Key)
            .ToList();

        return result;
    }

    private static void MergeAssignments(
        Dictionary<int, string> assignmentsByResponseId,
        List<GroqSchemaAssignment> batchAssignments,
        List<string> frozenNames,
        List<KeyValuePair<int, string>> batch)
    {
        var batchIds = batch.Select(response => response.Key).ToHashSet();
        var frozenByName = frozenNames.ToDictionary(name => name, name => name, StringComparer.OrdinalIgnoreCase);

        foreach (var assignment in batchAssignments)
        {
            if (!batchIds.Contains(assignment.Id) || assignmentsByResponseId.ContainsKey(assignment.Id))
            {
                continue;
            }

            var proposedName = assignment.Category?.Trim() ?? string.Empty;
            if (proposedName.Length == 0 || !frozenByName.TryGetValue(proposedName, out var frozenName))
            {
                continue;
            }

            assignmentsByResponseId[assignment.Id] = frozenName;
        }
    }

    private static List<string> FreezeCategoryNames(List<string> existingNames, List<string> proposedNames)
    {
        var frozenNames = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var name in existingNames.Concat(proposedNames))
        {
            if (seen.Add(name))
            {
                frozenNames.Add(name);
            }
        }

        return frozenNames;
    }

    private static List<string> CleanCategoryNames(IEnumerable<string>? names)
    {
        if (names == null)
        {
            return new List<string>();
        }

        var cleaned = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var name in names)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var trimmed = name.Trim();
            if (seen.Add(trimmed))
            {
                cleaned.Add(trimmed);
            }
        }

        return cleaned;
    }

    private static string FormatAdminInstructions(string? adminInstructions)
    {
        return string.IsNullOrWhiteSpace(adminInstructions)
            ? string.Empty
            : $"\nAdmin Guidance: {adminInstructions.Trim()}\n";
    }

    private static string FormatRawOutputs(List<string> rawOutputs)
    {
        if (rawOutputs.Count == 1)
        {
            return rawOutputs[0];
        }

        return string.Join(
            "\n\n",
            rawOutputs.Select((output, index) => $"Call {index + 1}:\n{output}"));
    }

    private static string LastRawOutput(List<string> rawOutputs)
    {
        return rawOutputs.Count == 0
            ? "No response was received from Groq."
            : rawOutputs[^1];
    }

    private static object CreateCategoryNamesSchema()
    {
        return new
        {
            type = "object",
            properties = new
            {
                categories = new
                {
                    type = "array",
                    items = new { type = "string" }
                }
            },
            required = new[] { "categories" },
            additionalProperties = false
        };
    }

    private static object CreateAssignmentSchema()
    {
        return new
        {
            type = "object",
            properties = new
            {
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
            required = new[] { "assignments" },
            additionalProperties = false
        };
    }
}
