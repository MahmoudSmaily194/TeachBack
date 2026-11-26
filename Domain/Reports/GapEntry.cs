namespace TeachBack.Domain.Reports;

public sealed record GapEntry(
    Guid ConceptId,
    string ConceptTitle,
    int PageNumber,
    string SegmentId,
    FinalConceptStatus Status,
    string Reason,
    string RecommendedAction,
    string? StudentQuote);