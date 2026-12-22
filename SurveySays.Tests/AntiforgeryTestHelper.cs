using System.Net.Http;
using System.Text.RegularExpressions;

namespace SurveySays.Tests;

/// <summary>
/// Reads the antiforgery token from an HTML form so host tests can post like a browser.
/// </summary>
public static class AntiforgeryTestHelper
{
    private static readonly Regex TokenRegex = new(
        "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Gets a verification token from <paramref name="html"/>, or throws when the form is missing.
    /// </summary>
    public static string GetRequestVerificationToken(string html)
    {
        var match = TokenRegex.Match(html);
        if (!match.Success)
        {
            throw new InvalidOperationException("The page did not include an antiforgery token.");
        }

        return match.Groups[1].Value;
    }

    /// <summary>
    /// Builds form content that includes the antiforgery token from a GET of <paramref name="tokenPageUrl"/>.
    /// </summary>
    public static async Task<FormUrlEncodedContent> CreateFormAsync(
        HttpClient client,
        string tokenPageUrl,
        IEnumerable<KeyValuePair<string, string>> fields)
    {
        var page = await client.GetAsync(tokenPageUrl);
        page.EnsureSuccessStatusCode();
        var html = await page.Content.ReadAsStringAsync();
        var token = GetRequestVerificationToken(html);

        var pairs = fields.ToList();
        pairs.Add(new KeyValuePair<string, string>("__RequestVerificationToken", token));
        return new FormUrlEncodedContent(pairs);
    }
}
