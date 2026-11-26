using System.Text;
using TeachBack.Services.Evaluation;
using TeachBack.Services.Llm;

namespace TeachBack.Services.Evaluation;

public sealed class ConceptEvaluationService(
    ILlmGateway gateway,
    PromptLibrary prompts,
    IOptions<LlmOptions> llm,
    ILogger<ConceptEvaluationService> logger) : IConceptEvaluationService
{
    private sealed record EvaluationResultDto(List<EvaluationItemDto>? Evaluations);
    private sealed record EvaluationItemDto(string? ConceptId, string? Assessment, string? Reason, string? SegmentId, int? Page, string? StudentQuote);

    public async Task<EvaluationOutcome> EvaluateMessageAsync(Session session, Message studentMessage, CancellationToken ct)
    {
        var request = BuildIncrementalRequest(session, studentMessage);
        try
        {
            var evaluations = await gateway.CompleteJsonAsync(request, session,
                text => ParseEvaluations(text, session, null, [studentMessage.Text]), ct);
            return new EvaluationOutcome(true, Apply(session, evaluations));
        }
        catch (AppException ex) when (ex.Code == ErrorCodes.AiMalformedResponse)
        {
            // Safe technical record only: no student text.
            session.TechnicalErrors.Add($"{DateTimeOffset.UtcNow:O} EVALUATION_INVALID");
            logger.LogWarning("Evaluation skipped for session {SessionId}: AI output invalid after retry", session.Id);
            return new EvaluationOutcome(false, []);
        }
    }

    public async Task<(IReadOnlyList<ConceptEvaluation> Results, bool UsedFallback)> FinalReviewAsync(Session session, CancellationToken ct)
    {
        var attempted = session.Concepts.Where(c => c.LatestAssessment is not null).ToList();
        var studentTexts = session.GetMessages().Where(m => m.Role == MessageRole.Student).Select(m => m.Text).ToList();
        var reviewed = new Dictionary<Guid, ConceptEvaluation>();
        var fallback = false;

        if (attempted.Count > 0 && studentTexts.Count > 0)
        {
            try
            {
                var allowed = attempted.Select(c => c.Id).ToHashSet();
                var request = BuildFinalRequest(session, attempted, studentTexts);
                var evaluations = await gateway.CompleteJsonAsync(request, session,
                    text => ParseEvaluations(text, session, allowed, studentTexts), ct);
                foreach (var e in evaluations.Where(e => e.Assessment != FinalConceptStatus.NotAddressed))
                    reviewed[e.ConceptId] = e;
            }
            catch (AppException ex) when (ex.Code.StartsWith("AI_", StringComparison.Ordinal))
            {
                fallback = true;
                logger.LogWarning("Final review fell back to incremental results for session {SessionId} ({Code})", session.Id, ex.Code);
            }
        }

        var incremental = BuildIncrementalResults(session).ToDictionary(r => r.ConceptId);
        fallback |= attempted.Any(c => !reviewed.ContainsKey(c.Id));

        var results = session.Concepts
            .Select(c => reviewed.TryGetValue(c.Id, out var r) ? r : incremental[c.Id])
            .ToList();
        return (results, fallback);
    }

    public IReadOnlyList<ConceptEvaluation> BuildIncrementalResults(Session session) =>
        session.Concepts.Select(c => c.LatestAssessment is { } assessment
            ? new ConceptEvaluation(c.Id, assessment, c.StatusReason ?? "Evaluated during the session.",
                c.EvidenceSegmentId ?? c.SegmentIds[0], c.EvidencePage ?? c.PageNumber, c.EvidenceQuote)
            : new ConceptEvaluation(c.Id, FinalConceptStatus.NotAddressed,
                "The student did not attempt to explain this concept.", c.SegmentIds[0], c.PageNumber, null)).ToList();

    // ---- request building ----

    private LlmRequest BuildIncrementalRequest(Session session, Message studentMessage)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"<current_concept_id>{session.CurrentConcept.Id}</current_concept_id>");
        sb.AppendLine("<concepts>");
        sb.AppendLine(RenderConcepts(session.Concepts));
        sb.AppendLine("</concepts>");
        sb.AppendLine("<lecture_segments>");
        sb.Append(PromptContextBuilder.RenderSegments(SegmentsFor(session, session.Concepts), Budget()));
        sb.AppendLine("</lecture_segments>");
        sb.AppendLine($"<student_message>{PromptContextBuilder.Escape(studentMessage.Text)}</student_message>");

        return new LlmRequest(LlmOperation.ConceptEvaluation, prompts.Get(PromptNames.Evaluation),
            [new LlmMessage(LlmRole.User, sb.ToString())], Math.Min(llm.Value.MaxOutputTokens, 1500), session.Id);
    }

    private LlmRequest BuildFinalRequest(Session session, List<Concept> attempted, List<string> studentTexts)
    {
        var budget = Budget();
        var sb = new StringBuilder();
        sb.AppendLine("<concepts>");
        sb.AppendLine(RenderConcepts(attempted));
        sb.AppendLine("</concepts>");
        sb.AppendLine("<lecture_segments>");
        sb.Append(PromptContextBuilder.RenderSegments(SegmentsFor(session, attempted), budget / 2));
        sb.AppendLine("</lecture_segments>");

        // Newest student messages first until the budget is used, then restore order.
        var kept = new List<string>();
        var used = 0;
        for (var i = studentTexts.Count - 1; i >= 0; i--)
        {
            used += studentTexts[i].Length;
            if (used > budget / 2) break;
            kept.Add(studentTexts[i]);
        }
        kept.Reverse();
        sb.AppendLine("<student_messages>");
        foreach (var text in kept) sb.AppendLine($"<student_message>{PromptContextBuilder.Escape(text)}</student_message>");
        sb.AppendLine("</student_messages>");

        return new LlmRequest(LlmOperation.FinalReview, prompts.Get(PromptNames.FinalReview),
            [new LlmMessage(LlmRole.User, sb.ToString())], Math.Min(llm.Value.MaxOutputTokens, 2000), session.Id);
    }

    private int Budget() => llm.Value.MaxInputTokens * 3;

    private static string RenderConcepts(IEnumerable<Concept> concepts) =>
        string.Join("\n", concepts.Select(c =>
            $"- id: {c.Id} | title: {PromptContextBuilder.Escape(c.Title)} | description: {PromptContextBuilder.Escape(c.Description)} | status: {c.Status}"));

    private static IEnumerable<ExtractedTextSegment> SegmentsFor(Session session, IEnumerable<Concept> concepts)
    {
        var ids = concepts.SelectMany(c => c.SegmentIds).ToHashSet();
        return session.Segments.Where(s => ids.Contains(s.Id));
    }

    // ---- validation & application ----

    private static List<ConceptEvaluation> ParseEvaluations(string text, Session session, HashSet<Guid>? allowed, IReadOnlyList<string> studentTexts)
    {
        var dto = JsonResponseParser.Parse<EvaluationResultDto>(text);
        if (dto.Evaluations is null) throw new MalformedAiResponseException("Missing evaluations array.");

        var results = new List<ConceptEvaluation>();
        var seen = new HashSet<Guid>();

        foreach (var item in dto.Evaluations)
        {
            if (!Guid.TryParse(item.ConceptId, out var conceptId)) throw new MalformedAiResponseException("Invalid concept id.");
            if (session.Concepts.All(c => c.Id != conceptId)) throw new MalformedAiResponseException("Unknown concept id.");
            if (!seen.Add(conceptId)) throw new MalformedAiResponseException("Duplicate concept evaluation.");
            if (allowed is not null && !allowed.Contains(conceptId)) continue;

            if (!Enum.TryParse<FinalConceptStatus>(item.Assessment, true, out var assessment) || !Enum.IsDefined(assessment))
                throw new MalformedAiResponseException("Invalid assessment value.");
            if (string.IsNullOrWhiteSpace(item.Reason)) throw new MalformedAiResponseException("Missing reason.");

            string? segmentId = null;
            int? page = null;
            if (assessment != FinalConceptStatus.NotAddressed || !string.IsNullOrWhiteSpace(item.SegmentId))
            {
                var segment = string.IsNullOrWhiteSpace(item.SegmentId) ? null : session.FindSegment(item.SegmentId.Trim());
                if (segment is null) throw new MalformedAiResponseException("Unknown segment reference.");
                if (item.Page is not null && item.Page != segment.PageNumber)
                    throw new MalformedAiResponseException("Page does not match the referenced segment.");
                segmentId = segment.Id;
                page = segment.PageNumber;
            }

            var reason = item.Reason.Trim();
            if (reason.Length > 400) reason = reason[..400];
            results.Add(new ConceptEvaluation(conceptId, assessment, reason, segmentId, page,
                QuoteValidator.Normalize(item.StudentQuote, studentTexts)));
        }
        return results;
    }

    private static List<Guid> Apply(Session session, IEnumerable<ConceptEvaluation> evaluations)
    {
        var updated = new List<Guid>();
        foreach (var e in evaluations)
        {
            if (e.Assessment == FinalConceptStatus.NotAddressed) continue; // no evidence -> no change

            var concept = session.Concepts.First(c => c.Id == e.ConceptId);
            concept.Status = e.Assessment switch
            {
                FinalConceptStatus.Understood => ConceptStatus.Understood,
                FinalConceptStatus.Incorrect => ConceptStatus.Clarifying,
                _ => ConceptStatus.InProgress
            };
            concept.StatusReason = e.Reason;
            concept.LatestAssessment = e.Assessment;
            concept.EvidenceSegmentId = e.SegmentId;
            concept.EvidencePage = e.Page;
            concept.EvidenceQuote = e.StudentQuote;
            updated.Add(concept.Id);
        }
        return updated;
    }
}