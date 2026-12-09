using System.Text;
using System.Text.Json;

namespace MvcHv.Models;

/// <summary>A question to answer using the documents in the vector store.</summary>
public sealed record AskDocumentsRequest
{
    public string? Question { get; init; }
}

public sealed class OpenAiDocumentResponse
{
    public string? Id { get; init; }
    public string? Model { get; init; }
    public long CreatedAt { get; init; }
    public string? Status { get; init; }
    public List<OpenAiDocumentOutput>? Output { get; init; }
}

public sealed class OpenAiDocumentOutput
{
    public string? Type { get; init; }
    public string? Status { get; init; }
    public List<OpenAiDocumentContent>? Content { get; init; }
    public List<OpenAiDocumentSearchResult>? Results { get; init; }
}

public sealed class OpenAiDocumentContent
{
    public string? Type { get; init; }
    public string? Text { get; init; }
    public List<OpenAiDocumentAnnotation>? Annotations { get; init; }
}

public sealed class OpenAiDocumentAnnotation
{
    public string? Type { get; init; }
    public string? FileId { get; init; }
    public string? Filename { get; init; }
    public int? Index { get; init; }
}

public sealed class OpenAiDocumentSearchResult
{
    public string? FileId { get; init; }
    public string? Filename { get; init; }
    public double? Score { get; init; }
    public string? Text { get; init; }
    public AnswerSourceAttributesViewModel? Attributes { get; init; }
}

public static class OpenAiDocumentResponseExtensions
{
    public static AnswersViewModel ToAnswer(
        this OpenAiDocumentResponse? response, string question, string vectorStoreId)
    {
        if (response is not { Status: "completed", Output: not null } ||
            string.IsNullOrWhiteSpace(response.Id) || string.IsNullOrWhiteSpace(response.Model) ||
            response.CreatedAt <= 0 || response.CreatedAt > DateTimeOffset.MaxValue.ToUnixTimeSeconds())
        {
            throw new JsonException("OpenAI returned an incomplete document response.");
        }

        var chunks = new List<AnswerChunkViewModel>();
        var searches = response.Output.Where(item => item.Type == "file_search_call").ToList();
        if (searches.Count == 0 || searches.Any(search => search.Status != "completed" || search.Results is null))
        {
            throw new JsonException("OpenAI returned incomplete file search results.");
        }

        foreach (var result in searches.SelectMany(search => search.Results!))
        {
            if (result.FileId is null || result.Filename is null || result.Score is null || result.Text is null)
            {
                throw new JsonException("OpenAI returned an invalid file search result.");
            }

            chunks.Add(new AnswerChunkViewModel
            {
                Rank = chunks.Count + 1,
                FileId = result.FileId,
                Filename = result.Filename,
                Score = result.Score.Value,
                Text = result.Text,
                Attributes = result.Attributes ?? new AnswerSourceAttributesViewModel()
            });
        }

        var answer = new StringBuilder();
        var citations = new List<AnswerCitationViewModel>();
        foreach (var message in response.Output.Where(item => item.Type == "message"))
        {
            if (message.Content is null)
            {
                throw new JsonException("OpenAI returned a message without content.");
            }

            foreach (var part in message.Content.Where(part => part.Type == "output_text"))
            {
                if (part.Text is null || part.Annotations is null)
                {
                    throw new JsonException("OpenAI returned an invalid answer part.");
                }

                if (answer.Length > 0)
                {
                    answer.Append('\n');
                }

                var offset = answer.Length;
                answer.Append(part.Text);
                foreach (var annotation in part.Annotations.Where(annotation => annotation.Type == "file_citation"))
                {
                    if (annotation.FileId is null || annotation.Filename is null || annotation.Index is null)
                    {
                        throw new JsonException("OpenAI returned an invalid file citation.");
                    }

                    citations.Add(new AnswerCitationViewModel
                    {
                        FileId = annotation.FileId,
                        Filename = annotation.Filename,
                        Index = offset + annotation.Index.Value,
                        Attributes = chunks.FirstOrDefault(chunk => chunk.FileId == annotation.FileId)?.Attributes
                            ?? new AnswerSourceAttributesViewModel()
                    });
                }
            }
        }

        if (string.IsNullOrWhiteSpace(answer.ToString()))
        {
            throw new JsonException("OpenAI returned no answer text.");
        }

        return new AnswersViewModel
        {
            SavedAt = DateTimeOffset.FromUnixTimeSeconds(response.CreatedAt),
            Query = question,
            Model = response.Model,
            VectorStoreId = vectorStoreId,
            Filters = new AnswerFilterViewModel { Type = "eq", Key = "geography", Value = "England" },
            ResponseId = response.Id,
            Answer = answer.ToString(),
            Citations = citations,
            Chunks = chunks
        };
    }
}
