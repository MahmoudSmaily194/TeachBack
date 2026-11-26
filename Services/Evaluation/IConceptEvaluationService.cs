namespace TeachBack.Services.Evaluation;

public sealed record EvaluationOutcome(bool Succeeded, IReadOnlyList<Guid> UpdatedConceptIds);

public interface IConceptEvaluationService
{
    /// <summary>Evaluates the new student message and updates the checklist. On invalid AI output the checklist is left untouched.</summary>
    Task<EvaluationOutcome> EvaluateMessageAsync(Session session, Message studentMessage, CancellationToken ct);

    /// <summary>Reviews every concept at session end. Falls back to incremental results if the AI is unavailable.</summary>
    Task<(IReadOnlyList<ConceptEvaluation> Results, bool UsedFallback)> FinalReviewAsync(Session session, CancellationToken ct);

    /// <summary>Builds per-concept results from the latest incremental evaluations (no AI call).</summary>
    IReadOnlyList<ConceptEvaluation> BuildIncrementalResults(Session session);
}