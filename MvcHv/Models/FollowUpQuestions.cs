using System.Text.Json;

namespace MvcHv.Models;

public sealed class FollowUpQuestionsRequest
{
    public string? Query { get; set; }

    public string? Answer { get; set; }

    public List<string> Chunks { get; set; } = [];
}

public sealed class FollowUpQuestionsResponse
{
    public List<string> Questions { get; init; } = [];
}

public sealed class ChatCompletionResponse
{
    public List<ChatCompletionChoice> Choices { get; init; } = [];
}

public sealed class ChatCompletionChoice
{
    public ChatCompletionMessage Message { get; init; } = new();
}

public sealed class ChatCompletionMessage
{
    public string Content { get; init; } = string.Empty;
}

public static class FollowUpQuestions
{
    public const int Count = 3;

    private const string SystemPrompt = """
        Given the user's question, the answer (when provided) and these excerpts, propose 3 follow up questions the user is likely to ask next.
        Rules: each answerable from the excerpts, under 12 words, no overlap with what was already answered, each on a different angle.
        Return JSON: {"questions": ["...", "...", "..."]}
        """;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static object ToChatRequest(this FollowUpQuestionsRequest request, string model) => new
    {
        model,
        response_format = new { type = "json_object" },
        messages = new object[]
        {
            new { role = "system", content = SystemPrompt },
            new { role = "user", content = request.ToPrompt() }
        }
    };

    public static FollowUpQuestionsResponse ToFollowUpQuestions(this ChatCompletionResponse? response)
    {
        var content = response?.Choices.FirstOrDefault()?.Message.Content;

        if (string.IsNullOrWhiteSpace(content))
        {
            return new FollowUpQuestionsResponse();
        }

        var parsed = JsonSerializer.Deserialize<FollowUpQuestionsResponse>(content, JsonOptions);

        return new FollowUpQuestionsResponse
        {
            Questions = (parsed?.Questions ?? [])
                .Where(question => !string.IsNullOrWhiteSpace(question))
                .Select(question => question.Trim())
                .Take(Count)
                .ToList()
        };
    }

    private static string ToPrompt(this FollowUpQuestionsRequest request)
    {
        var excerpts = string.Join(
            "\n\n",
            request.Chunks.Select((chunk, index) => $"[{index + 1}] {chunk}"));

        var answer = string.IsNullOrWhiteSpace(request.Answer) ? string.Empty : $"Answer:\n{request.Answer}\n\n";

        return $"Question:\n{request.Query}\n\n{answer}Excerpts:\n{excerpts}";
    }
}
