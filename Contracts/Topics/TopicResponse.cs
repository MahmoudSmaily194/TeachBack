namespace TeachBack.Contracts.Topics;

public sealed record ConceptSummaryResponse(Guid Id, int Position, string Title, string Description, int PageNumber, IReadOnlyList<string> SegmentIds);

public sealed record TopicResponse(
    Guid Id,
    Guid DocumentId,
    string Title,
    string Description,
    int StartPage,
    int EndPage,
    IReadOnlyList<ConceptSummaryResponse> KeyConcepts);