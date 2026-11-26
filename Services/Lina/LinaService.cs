using System.Text;
using TeachBack.Services.Evaluation;
using TeachBack.Services.Lina;
using TeachBack.Services.Llm;
using TeachBack.Services.Sessions;

namespace TeachBack.Services.Lina;

public sealed class LinaService(
    ISessionService sessionService,
    IConceptEvaluationService evaluation,
    ILlmGateway gateway,
    PromptLibrary prompts,
    IClock clock,
    IOptions<LimitsOptions> limits,
    IOptions<LlmOptions> llm) : ILinaService
{
    public async Task<SendMessageResult> SendMessageAsync(Guid sessionId, string clientMessageId, string text, CancellationToken ct)
    {
        var session = await sessionService.GetRequiredAsync(sessionId, ct);
        using var lease = await session.AcquireAsync(ct);

        // Idempotency: a repeated client message id returns the original result without new work.
        if (session.ProcessedMessages.TryGetValue(clientMessageId, out var prior))
            return new SendMessageResult(session, prior.Student, prior.Lina, prior.EvaluationFailed, true);

        SessionGuard.EnsureActive(session);

        var trimmed = text.Trim();
        var l = limits.Value;
        if (trimmed.Length == 0) throw AppErrors.Validation("The message cannot be empty.");
        if (trimmed.Length > l.MaxStudentMessageCharacters) throw AppErrors.MessageTooLong(l.MaxStudentMessageCharacters);
        if (session.MessageCount + 2 > l.MaxMessagesPerSession) throw AppErrors.MessageLimitReached();

        var student = new Message(Guid.NewGuid(), session.Id, MessageRole.Student, trimmed, clock.UtcNow, MessageType.Explanation);
        var snapshot = session.Concepts.Select(c => c.Clone()).ToList();
        var previousIndex = session.CurrentConceptIndex;
        session.AddMessage(student);

        try
        {
            var outcome = await evaluation.EvaluateMessageAsync(session, student, ct);
            AdvanceIfUnderstood(session);

            var reply = await GenerateReplyAsync(session, student, ct);
            var lina = new Message(Guid.NewGuid(), session.Id, MessageRole.Lina, reply, clock.UtcNow,
                session.Mode == SessionMode.HintFirst ? MessageType.Hint : MessageType.Question);
            session.AddMessage(lina);

            var exchange = new MessageExchange(student, lina, !outcome.Succeeded);
            session.ProcessedMessages[clientMessageId] = exchange;
            await sessionService.TouchAsync(session, ct);
            return new SendMessageResult(session, student, lina, exchange.EvaluationFailed, false);
        }
        catch
        {
            // Nothing is half-applied: remove the student message and restore the checklist.
            session.RemoveMessage(student);
            for (var i = 0; i < snapshot.Count; i++) session.Concepts[i].CopyStateFrom(snapshot[i]);
            session.CurrentConceptIndex = previousIndex;
            throw;
        }
    }

    public async Task<HintResult> RequestHintAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await sessionService.GetRequiredAsync(sessionId, ct);
        using var lease = await session.AcquireAsync(ct);
        SessionGuard.EnsureActive(session);
        if (session.MessageCount + 1 > limits.Value.MaxMessagesPerSession) throw AppErrors.MessageLimitReached();

        var concept = session.CurrentConcept;
        var lastStudent = session.GetMessages().LastOrDefault(m => m.Role == MessageRole.Student)?.Text;
        var segments = session.Segments.Where(s => concept.SegmentIds.Contains(s.Id));
        var context = BuildContext(session, concept, segments, lastStudent, excludeLastFromHistory: false,
            task: "Write one hint for the current concept now.");

        var request = new LlmRequest(LlmOperation.HintGeneration, prompts.Get(PromptNames.LinaHint),
            [new LlmMessage(LlmRole.User, context)], Math.Min(llm.Value.MaxOutputTokens, 400), session.Id);
        var response = await gateway.CompleteTextAsync(request, session, ct);

        var text = LinaTextFormatter.Format(response.Text);
        if (text.Length == 0) throw AppErrors.AiMalformedResponse();

        var message = new Message(Guid.NewGuid(), session.Id, MessageRole.Lina, text, clock.UtcNow, MessageType.Hint);
        session.AddMessage(message);
        session.HintCount++;
        await sessionService.TouchAsync(session, ct);
        return new HintResult(session, message);
    }

    public async Task<NextConceptResult> NextConceptAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await sessionService.GetRequiredAsync(sessionId, ct);
        using var lease = await session.AcquireAsync(ct);
        SessionGuard.EnsureActive(session);
        if (session.CurrentConceptIndex + 1 >= session.Concepts.Count) throw AppErrors.NoNextConcept();
        if (session.MessageCount + 1 > limits.Value.MaxMessagesPerSession) throw AppErrors.MessageLimitReached();

        // The skipped concept keeps its status and evidence untouched.
        session.CurrentConceptIndex++;
        var next = session.CurrentConcept;
        var message = new Message(Guid.NewGuid(), session.Id, MessageRole.Lina,
            $"Okay, let's look at \"{next.Title}\". How would you explain it in your own words?",
            clock.UtcNow, MessageType.Question);
        session.AddMessage(message);
        await sessionService.TouchAsync(session, ct);
        return new NextConceptResult(session, message);
    }

    private async Task<string> GenerateReplyAsync(Session session, Message student, CancellationToken ct)
    {
        var concept = session.CurrentConcept;
        var segments = session.Segments.OrderBy(s => concept.SegmentIds.Contains(s.Id) ? 0 : 1);
        var context = BuildContext(session, concept, segments, student.Text, excludeLastFromHistory: true,
            task: "Reply as Lina now.");

        var request = new LlmRequest(LlmOperation.LinaConversation, prompts.Get(PromptNames.LinaSystem),
            [new LlmMessage(LlmRole.User, context)], Math.Min(llm.Value.MaxOutputTokens, 400), session.Id);
        var response = await gateway.CompleteTextAsync(request, session, ct);

        var text = LinaTextFormatter.Format(response.Text);
        return text.Length == 0 ? throw AppErrors.AiMalformedResponse() : text;
    }

    private string BuildContext(Session session, Concept concept, IEnumerable<ExtractedTextSegment> segments,
        string? latestStudentMessage, bool excludeLastFromHistory, string task)
    {
        var history = session.GetMessages().ToList();
        if (excludeLastFromHistory && history.Count > 0) history.RemoveAt(history.Count - 1);
        var recent = history.TakeLast(limits.Value.RecentMessageCount);

        var sb = new StringBuilder();
        sb.AppendLine($"<session_mode>{session.Mode}</session_mode>");
        sb.AppendLine($"<topic>{PromptContextBuilder.Escape(session.Topic.Title)}: {PromptContextBuilder.Escape(session.Topic.Description)}</topic>");
        sb.AppendLine($"<current_concept>{PromptContextBuilder.Escape(concept.Title)}: {PromptContextBuilder.Escape(concept.Description)}</current_concept>");
        sb.AppendLine("<progress>");
        sb.AppendLine(PromptContextBuilder.RenderProgress(session.Concepts));
        sb.AppendLine("</progress>");
        sb.AppendLine("<lecture_notes>");
        sb.Append(PromptContextBuilder.RenderSegments(segments, llm.Value.MaxInputTokens * 3));
        sb.AppendLine("</lecture_notes>");
        sb.AppendLine("<conversation_history>");
        sb.AppendLine(PromptContextBuilder.RenderHistory(recent));
        sb.AppendLine("</conversation_history>");
        if (latestStudentMessage is not null)
            sb.AppendLine($"<latest_student_message>{PromptContextBuilder.Escape(latestStudentMessage)}</latest_student_message>");
        sb.AppendLine(task);
        return sb.ToString();
    }

    private static void AdvanceIfUnderstood(Session session)
    {
        if (session.CurrentConcept.Status != ConceptStatus.Understood) return;
        var count = session.Concepts.Count;
        for (var step = 1; step < count; step++)
        {
            var index = (session.CurrentConceptIndex + step) % count;
            if (session.Concepts[index].Status == ConceptStatus.Understood) continue;
            session.CurrentConceptIndex = index;
            return;
        }
    }
}