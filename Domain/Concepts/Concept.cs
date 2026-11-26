namespace TeachBack.Domain.Concepts;

public sealed class Concept
{
    public required Guid Id { get; init; }
    public required Guid TopicId { get; init; }
    public required int Position { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required IReadOnlyList<string> SegmentIds { get; init; }
    public required int PageNumber { get; init; }

    public ConceptStatus Status { get; set; } = ConceptStatus.NotExplored;
    public string? StatusReason { get; set; }
    public FinalConceptStatus? LatestAssessment { get; set; }
    public string? EvidenceSegmentId { get; set; }
    public int? EvidencePage { get; set; }
    public string? EvidenceQuote { get; set; }
    public FinalConceptStatus? FinalStatus { get; set; }
    public string? FinalReason { get; set; }

    public Concept Clone() => (Concept)MemberwiseClone();

    public void CopyStateFrom(Concept other)
    {
        Status = other.Status; StatusReason = other.StatusReason; LatestAssessment = other.LatestAssessment;
        EvidenceSegmentId = other.EvidenceSegmentId; EvidencePage = other.EvidencePage;
        EvidenceQuote = other.EvidenceQuote; FinalStatus = other.FinalStatus; FinalReason = other.FinalReason;
    }
}