namespace TeachBack.Domain.Concepts;

/// <summary>A validated, evidence-backed evaluation of one concept.</summary>
public sealed record ConceptEvaluation(
    Guid ConceptId,
    FinalConceptStatus Assessment,
    string Reason,
    string? SegmentId,
    int? Page,
    string? StudentQuote);