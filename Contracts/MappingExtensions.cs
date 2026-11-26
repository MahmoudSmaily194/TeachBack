
using TeachBack.Contracts.Documents;
using TeachBack.Contracts.Messages;
using TeachBack.Contracts.Reports;
using TeachBack.Contracts.Sessions;
using TeachBack.Contracts.Topics;
namespace TeachBack.Contracts;

public static class MappingExtensions
{
    public static DocumentResponse ToResponse(this Document d) =>
        new(d.Id, d.FileName, d.SizeBytes, d.PageCount, d.TotalCharacters, d.CreatedAt, d.ExpiresAt, d.IsSampleData);

    public static TopicResponse ToResponse(this Topic t) =>
        new(t.Id, t.DocumentId, t.Title, t.Description, t.StartPage, t.EndPage,
            t.KeyConcepts.Select(c => new ConceptSummaryResponse(c.Id, c.Position, c.Title, c.Description, c.PageNumber, c.SegmentIds)).ToList());

    public static MessageResponse ToResponse(this Message m, bool isSampleData) =>
        new(m.Id, m.Role, m.Text, m.Type, m.CreatedAt, isSampleData && m.Role == MessageRole.Lina);

    public static ChecklistResponse ToChecklist(this Session s) =>
        new(s.Id, s.CurrentConceptIndex, s.AllConceptsUnderstood(),
            s.Concepts.Select(c => new ConceptProgressResponse(c.Id, c.Position, c.Title, c.PageNumber, c.SegmentIds,
                c.Status, c.StatusReason, c.EvidenceSegmentId, c.EvidencePage)).ToList());

    public static bool AllConceptsUnderstood(this Session s) => s.Concepts.All(c => c.Status == ConceptStatus.Understood);

    public static SessionResponse ToResponse(this Session s) =>
        new(s.Id, s.DocumentId, s.Topic.ToResponse(), s.State, s.Mode, s.CurrentConceptIndex, s.HintCount,
            s.AiCallCount, s.MessageCount, s.GetMessages().Select(m => m.ToResponse(s.IsSampleData)).ToList(),
            s.ToChecklist(), s.CreatedAt, s.LastActivityAt, s.ExpiresAt, s.IsSampleData);

    public static ReportResponse ToResponse(this Report r) =>
        new(r.SessionId, r.IsProvisional, r.UsedIncrementalResultsOnly, r.IsSampleData,
            new ReportSummaryResponse(r.TotalConcepts, r.UnderstoodCount, r.PartialCount, r.IncorrectCount, r.NotAddressedCount),
            r.Gaps.Select(g => new GapEntryResponse(g.ConceptId, g.ConceptTitle, g.PageNumber, g.SegmentId, g.Status,
                g.Reason, g.RecommendedAction, g.StudentQuote)).ToList(),
            new SessionStatisticsResponse(r.Duration.TotalSeconds, r.TotalMessageCount, r.HintCount, r.ConceptsCovered, r.GeneratedAt));

    public static SendMessageResponse ToResponse(this SendMessageResult r) =>
        new(r.Student.ToResponse(r.Session.IsSampleData), r.Lina.ToResponse(r.Session.IsSampleData), r.Session.ToChecklist(),
            r.EvaluationFailed, r.Session.AllConceptsUnderstood(), r.Replayed, r.Session.IsSampleData);

    public static HintResponse ToResponse(this HintResult r) =>
        new(r.Message.ToResponse(r.Session.IsSampleData), r.Session.HintCount, r.Session.IsSampleData);

    public static NextConceptResponse ToResponse(this NextConceptResult r) =>
        new(r.Message.ToResponse(r.Session.IsSampleData), r.Session.CurrentConceptIndex, r.Session.ToChecklist());
}