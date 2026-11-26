namespace TeachBack.Domain.Reports;

public sealed record Report(
    Guid SessionId,
    bool IsProvisional,
    int TotalConcepts,
    int UnderstoodCount,
    int PartialCount,
    int IncorrectCount,
    int NotAddressedCount,
    IReadOnlyList<GapEntry> Gaps,
    TimeSpan Duration,
    int TotalMessageCount,
    int HintCount,
    int ConceptsCovered,
    DateTimeOffset GeneratedAt,
    bool UsedIncrementalResultsOnly,
    bool IsSampleData);