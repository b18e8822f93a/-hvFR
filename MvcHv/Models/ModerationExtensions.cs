using System.Text.RegularExpressions;

namespace MvcHv.Models;

public static class ModerationExtensions
{
    public static bool ContainsBadWord(this string text, IEnumerable<string> badWords) =>
        Regex.Split(text.ToLowerInvariant(), @"\W+")
            .Any(word => badWords.Contains(word, StringComparer.OrdinalIgnoreCase));
}
