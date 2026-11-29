namespace MvcHv.Models;

public sealed class AnswersViewModel
{
    public DateTimeOffset SavedAt { get; init; }

    public string Query { get; init; } = string.Empty;

    public string Model { get; init; } = string.Empty;

    public string VectorStoreId { get; init; } = string.Empty;

    public AnswerFilterViewModel Filters { get; init; } = new();

    public string ResponseId { get; init; } = string.Empty;

    public string Answer { get; init; } = string.Empty;

    public List<AnswerCitationViewModel> Citations { get; init; } = [];

    public List<AnswerChunkViewModel> Chunks { get; init; } = [];
}

public sealed class AnswerFilterViewModel
{
    public string Type { get; init; } = string.Empty;

    public string Key { get; init; } = string.Empty;

    public string Value { get; init; } = string.Empty;
}

public sealed class AnswerCitationViewModel
{
    public string FileId { get; init; } = string.Empty;

    public string Filename { get; init; } = string.Empty;

    public int Index { get; init; }

    public AnswerSourceAttributesViewModel Attributes { get; init; } = new();
}

public sealed class AnswerChunkViewModel
{
    public int Rank { get; init; }

    public string FileId { get; init; } = string.Empty;

    public string Filename { get; init; } = string.Empty;

    public double Score { get; init; }

    public AnswerSourceAttributesViewModel Attributes { get; init; } = new();

    public string Text { get; init; } = string.Empty;
}

public sealed class AnswerSourceAttributesViewModel
{
    public string Hash { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string SourceUrl { get; init; } = string.Empty;

    public string DocId { get; init; } = string.Empty;

    public string Geography { get; init; } = string.Empty;
}
