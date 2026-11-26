namespace TeachBack.Domain.Topics;

public sealed class Topic
{
    public required Guid Id { get; init; }
    public required Guid DocumentId { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required int StartPage { get; init; }
    public required int EndPage { get; init; }
    public required IReadOnlyList<Concept> KeyConcepts { get; init; }
}