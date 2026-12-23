using Microsoft.Extensions.Configuration;
using SurveySays.Services;

namespace SurveySays.Tests;

/// <summary>
/// Unit tests for two-phase Groq categorization, leftover answers, and frozen category names.
/// </summary>
public class GroqCategorizationServiceTests
{
    [Fact]
    public async Task GenerateCategoriesAsync_UsesSampleForNamesThenAssignsEveryPendingAnswer()
    {
        var pending = CreatePending(45);
        var handler = new FakeGroqHandler(request =>
        {
            if (request.SchemaName == "category_names")
            {
                return """{"categories":["Fruit","Color"]}""";
            }

            var assignments = ParseResponseIds(request.Prompt)
                .Select(id => $"{{\"id\":{id},\"category\":\"Fruit\"}}");
            return $"{{\"assignments\":[{string.Join(",", assignments)}]}}";
        });
        var service = CreateService(handler);

        var result = await service.GenerateCategoriesAsync(
            "Name a fruit",
            ["Fruit"],
            pending);

        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal("category_names", handler.Requests[0].SchemaName);
        Assert.Equal("category_assignments", handler.Requests[1].SchemaName);

        var sampleIds = ParseSampleIds(handler.Requests[0].Prompt);
        Assert.Equal(CategorizationBatching.Phase1SampleSize, sampleIds.Count);
        Assert.Equal(1, sampleIds[0]);
        Assert.Equal(45, sampleIds[^1]);
        Assert.DoesNotContain("Responses to Assign:", handler.Requests[0].Prompt);
        Assert.Contains("- Fruit", handler.Requests[0].Prompt);

        var assignedIds = ParseAssignedIds(handler.Requests[1].Prompt);
        Assert.Equal(45, assignedIds.Count);
        Assert.Contains("- Fruit", handler.Requests[1].Prompt);
        Assert.Contains("- Color", handler.Requests[1].Prompt);
        Assert.DoesNotContain("Sample Responses:", handler.Requests[1].Prompt);

        Assert.Empty(result.UnassignedResponseIds);
        Assert.Equal(45, result.Categories.SelectMany(category => category.AssignedResponseIds).Count());
        Assert.Contains(result.Categories, category => category.CategoryName == "Fruit" && !category.IsNew);
        Assert.DoesNotContain(result.Categories, category => category.CategoryName == "Color");
    }

    [Fact]
    public async Task GenerateCategoriesAsync_MoreThanFiftyPending_AssignsInBatchesAgainstFrozenNames()
    {
        var pending = CreatePending(51);
        var handler = new FakeGroqHandler(request =>
        {
            if (request.SchemaName == "category_names")
            {
                Assert.Equal(CategorizationBatching.Phase1SampleSize, ParseSampleIds(request.Prompt).Count);
                return """{"categories":["Fruit"]}""";
            }

            Assert.Contains("Allowed Categories:", request.Prompt);
            Assert.Contains("- Fruit", request.Prompt);
            var assignments = ParseResponseIds(request.Prompt)
                .Select(id => $"{{\"id\":{id},\"category\":\"Fruit\"}}");
            return $"{{\"assignments\":[{string.Join(",", assignments)}]}}";
        });
        var service = CreateService(handler);

        var result = await service.GenerateCategoriesAsync(
            "Name a fruit",
            [],
            pending);

        Assert.Equal(3, handler.Requests.Count);
        Assert.Equal("category_names", handler.Requests[0].SchemaName);
        Assert.Equal(50, ParseAssignedIds(handler.Requests[1].Prompt).Count);
        Assert.Equal(51, Assert.Single(ParseAssignedIds(handler.Requests[2].Prompt)));
        Assert.Empty(result.UnassignedResponseIds);
        Assert.Equal(51, Assert.Single(result.Categories).AssignedResponseIds.Count);
    }

    [Fact]
    public async Task GenerateCategoriesAsync_UnknownOrOmittedAssignments_StayUnassigned()
    {
        var pending = CreatePending(3);
        var handler = new FakeGroqHandler(request =>
        {
            if (request.SchemaName == "category_names")
            {
                return """{"categories":["Fruit"]}""";
            }

            return """
            {"assignments":[
                {"id":1,"category":"Fruit"},
                {"id":2,"category":"Invented"},
                {"id":99,"category":"Fruit"}
            ]}
            """;
        });
        var service = CreateService(handler);

        var result = await service.GenerateCategoriesAsync(
            "Name a fruit",
            [],
            pending);

        Assert.Equal(new[] { 1 }, result.Categories.Single().AssignedResponseIds);
        Assert.Equal(new[] { 2, 3 }, result.UnassignedResponseIds);
        Assert.DoesNotContain(result.Categories, category => category.CategoryName == "Invented");
    }

    [Fact]
    public async Task GenerateCategoriesAsync_MissingApiKey_ThrowsWithoutCallingGroq()
    {
        var handler = new FakeGroqHandler(_ => """{"categories":["Fruit"]}""");
        var service = CreateService(handler, apiKey: "");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.GenerateCategoriesAsync("Name a fruit", [], CreatePending(1)));

        Assert.Contains("Groq:ApiKey", exception.Message);
        Assert.Empty(handler.Requests);
    }

    private static GroqCategorizationService CreateService(FakeGroqHandler handler, string apiKey = "test-groq-key")
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Groq:ApiKey"] = apiKey
            })
            .Build();

        return new GroqCategorizationService(new HttpClient(handler), configuration);
    }

    private static Dictionary<int, string> CreatePending(int count)
    {
        return Enumerable.Range(1, count).ToDictionary(id => id, id => $"answer {id}");
    }

    private static List<int> ParseSampleIds(string prompt)
    {
        return ParseIdsAfter(prompt, "Sample Responses:");
    }

    private static List<int> ParseAssignedIds(string prompt)
    {
        return ParseIdsAfter(prompt, "Responses to Assign:");
    }

    private static List<int> ParseResponseIds(string prompt)
    {
        if (prompt.Contains("Sample Responses:", StringComparison.Ordinal))
        {
            return ParseSampleIds(prompt);
        }

        return ParseAssignedIds(prompt);
    }

    private static List<int> ParseIdsAfter(string prompt, string marker)
    {
        var start = prompt.IndexOf(marker, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Prompt did not contain '{marker}'.");
        var block = prompt[(start + marker.Length)..];
        var ids = new List<int>();

        foreach (var line in block.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var separator = line.IndexOf(':');
            if (separator <= 0)
            {
                continue;
            }

            if (int.TryParse(line[..separator], out var id))
            {
                ids.Add(id);
            }
        }

        return ids;
    }
}
