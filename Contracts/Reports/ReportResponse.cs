namespace TeachBack.Contracts.Reports;

public sealed record ReportSummaryResponse(int TotalConcepts, int Understood, int Partial, int Incorrect, int NotAddressed);

public sealed record GapEntryResponse(
    Guid ConceptId,
    string ConceptTitle,
    int PageNumber,
    string SegmentId,
    FinalConceptStatus Status,
    string Reason,
    string RecommendedAction,
    string? StudentQuote);

public sealed record SessionStatisticsResponse(
    double DurationSeconds,
    int TotalMessageCount,
    int HintCount,
    int ConceptsCovered,
    DateTimeOffset GeneratedAt);

public sealed record ReportResponse(
    Guid SessionId,
    bool IsProvisional,
    bool UsedIncrementalResultsOnly,
    bool IsSampleData,
    ReportSummaryResponse Summary,
    IReadOnlyList<GapEntryResponse> Gaps,
    SessionStatisticsResponse Statistics);