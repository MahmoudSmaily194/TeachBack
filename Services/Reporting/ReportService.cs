using TeachBack.Services.Evaluation;
using TeachBack.Services.Reporting;

namespace TeachBack.Services.Reporting;

public sealed class ReportService(IConceptEvaluationService evaluation, IClock clock) : IReportService
{
    public async Task<Report> BuildFinalAsync(Session session, DateTimeOffset endedAt, CancellationToken ct)
    {
        var (results, fallback) = await evaluation.FinalReviewAsync(session, ct);
        foreach (var r in results)
        {
            var concept = session.Concepts.First(c => c.Id == r.ConceptId);
            concept.FinalStatus = r.Assessment;
            concept.FinalReason = r.Reason;
        }
        return Build(session, results, isProvisional: false, endedAt, fallback);
    }

    public Report BuildProvisional(Session session) =>
        Build(session, evaluation.BuildIncrementalResults(session), isProvisional: true, clock.UtcNow, false);

    private static Report Build(Session session, IReadOnlyList<ConceptEvaluation> results, bool isProvisional,
        DateTimeOffset until, bool fallback)
    {
        var messages = session.GetMessages();
        var studentTexts = messages.Where(m => m.Role == MessageRole.Student).Select(m => m.Text).ToList();
        var gaps = new List<GapEntry>();

        foreach (var concept in session.Concepts)
        {
            var r = results.First(x => x.ConceptId == concept.Id);
            if (r.Assessment == FinalConceptStatus.Understood) continue;

            var page = r.Page ?? concept.PageNumber;
            var segmentId = r.SegmentId ?? concept.SegmentIds[0];
            gaps.Add(new GapEntry(concept.Id, concept.Title, page, segmentId, r.Assessment, r.Reason,
                RecommendedAction(r.Assessment, concept.Title, page, segmentId),
                QuoteValidator.Normalize(r.StudentQuote, studentTexts)));
        }

        int Count(FinalConceptStatus s) => results.Count(r => r.Assessment == s);

        return new Report(
            session.Id, isProvisional, session.Concepts.Count,
            Count(FinalConceptStatus.Understood), Count(FinalConceptStatus.Partial),
            Count(FinalConceptStatus.Incorrect), Count(FinalConceptStatus.NotAddressed),
            gaps, until - session.CreatedAt, messages.Count, session.HintCount,
            results.Count(r => r.Assessment != FinalConceptStatus.NotAddressed),
            until, fallback, session.IsSampleData);
    }

    /// <summary>Points the student to the material without revealing the answer.</summary>
    private static string RecommendedAction(FinalConceptStatus status, string title, int page, string segmentId) => status switch
    {
        FinalConceptStatus.NotAddressed =>
            $"Read page {page} (extracted section {segmentId}), then try explaining \"{title}\" in your own words.",
        FinalConceptStatus.Incorrect =>
            $"Re-read page {page} (extracted section {segmentId}) carefully and compare it with your explanation of \"{title}\".",
        _ => $"Revisit page {page} (extracted section {segmentId}) and look for details your explanation of \"{title}\" left out."
    };
}