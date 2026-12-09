using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MvcHv.Models;

public static class ModerationExtensions
{
    public static bool ContainsBadWord(this string text, IEnumerable<string> badWords) =>
        Regex.Split(text.ToLowerInvariant(), @"\W+")
            .Any(word => badWords.Contains(word, StringComparer.OrdinalIgnoreCase));

    public static async Task<string?> ModerationErrorAsync(
        this string text, IWebHostEnvironment environment, HttpClient client, ILogger logger,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("ModerationErrorAsync started.");
        var badWordsPath = Path.Combine(environment.ContentRootPath, "App_Data", "badwords.json");
        var badWords = JsonSerializer.Deserialize<string[]>(await File.ReadAllTextAsync(badWordsPath, cancellationToken)) ?? [];
        if (text.ContainsBadWord(badWords))
        {
            logger.LogInformation("ModerationErrorAsync rejected a query containing a bad word.");
            return "The query contains inappropriate language.";
        }

        using var moderation = await client.PostAsJsonAsync(
            "v1/moderations", new { model = "omni-moderation-latest", input = text }, cancellationToken);
        moderation.EnsureSuccessStatusCode();
        var result = await moderation.Content.ReadFromJsonAsync<ModerationResponse>(cancellationToken);
        var flagged = result?.Results.Any(item => item.Flagged) == true;
        var categories = result?.Results
            .SelectMany(item => item.Categories)
            .Where(category => category.Value)
            .Select(category => category.Key)
            .Distinct()
            .ToArray() ?? [];
        logger.LogInformation("Moderation result: Flagged={Flagged}, Categories={Categories}",
            flagged, string.Join(", ", categories));

        return flagged ? "The query was flagged by content moderation." : null;
    }
}
