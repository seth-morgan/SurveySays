using System.Net;
using System.Text;
using System.Text.Json;

namespace SurveySays.Tests;

/// <summary>
/// Records Groq chat-completion requests and returns canned JSON for two-phase categorization tests.
/// </summary>
public sealed class FakeGroqHandler : HttpMessageHandler
{
    private readonly Func<RecordedGroqRequest, string> reply;

    public FakeGroqHandler(Func<RecordedGroqRequest, string> reply)
    {
        this.reply = reply;
    }

    public List<RecordedGroqRequest> Requests { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = request.Content == null
            ? string.Empty
            : await request.Content.ReadAsStringAsync(cancellationToken);

        using var document = JsonDocument.Parse(body);
        var schemaName = document.RootElement
            .GetProperty("response_format")
            .GetProperty("json_schema")
            .GetProperty("name")
            .GetString() ?? string.Empty;
        var prompt = document.RootElement
            .GetProperty("messages")[0]
            .GetProperty("content")
            .GetString() ?? string.Empty;

        var recorded = new RecordedGroqRequest(schemaName, prompt, body);
        Requests.Add(recorded);

        var content = reply(recorded);
        var payload = JsonSerializer.Serialize(new
        {
            choices = new[]
            {
                new
                {
                    message = new { content }
                }
            }
        });

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
    }
}

/// <summary>
/// One recorded Groq request body, reduced to the schema name and user prompt.
/// </summary>
public sealed record RecordedGroqRequest(string SchemaName, string Prompt, string Body);
