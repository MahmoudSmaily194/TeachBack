namespace TeachBack.Contracts.Sessions;

public sealed record ConceptProgressResponse(
    Guid Id,
    int Position,
    string Title,
    int PageNumber,
    IReadOnlyList<string> SegmentIds,
    ConceptStatus Status,
    string? StatusReason,
    string? EvidenceSegmentId,
    int? EvidencePage);

public sealed record ChecklistResponse(
    Guid SessionId,
    int CurrentConceptIndex,
    bool AllConceptsUnderstood,
    IReadOnlyList<ConceptProgressResponse> Concepts);