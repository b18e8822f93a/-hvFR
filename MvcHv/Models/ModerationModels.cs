using System.Text.Json.Serialization;

namespace MvcHv.Models;

public class ModerationResponse
{
    [JsonPropertyName("results")]
    public List<ModerationResult> Results { get; set; } = [];
}

public class ModerationResult
{
    [JsonPropertyName("flagged")]
    public bool Flagged { get; set; }
}
