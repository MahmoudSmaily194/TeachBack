using TeachBack.Services.Documents;
using TeachBack.Services.Reporting;
using TeachBack.Services.Sessions;

namespace TeachBack.Services.Sessions;

public sealed class SessionService(
    ISessionStore sessions,
    IDocumentStore documents,
    IDocumentProcessingService documentService,
    IReportService reports,
    IClock clock,
    IOptions<LimitsOptions> limits,
    ILogger<SessionService> logger) : ISessionService
{
    public async Task<Session> CreateAsync(Guid documentId, Guid topicId, SessionMode mode, CancellationToken ct)
    {
        var document = await documentService.GetAsync(documentId, ct);
        var topics = document.Topics
            ?? throw AppErrors.InvalidTopic("Topics have not been extracted yet. Call GET /api/documents/{id}/topics first.");
        var topic = topics.FirstOrDefault(t => t.Id == topicId)
            ?? throw AppErrors.InvalidTopic("The topic does not belong to this document.");

        if (document.IsSampleData && !ReferenceEquals(topic, topics[0]))
            throw AppErrors.InvalidTopic("The demo supports only the first sample topic.");

        var segments = document.Segments.Where(s => s.PageNumber >= topic.StartPage && s.PageNumber <= topic.EndPage).ToList();
        var pages = document.Pages.Where(p => p.PageNumber >= topic.StartPage && p.PageNumber <= topic.EndPage).ToList();
        var concepts = topic.KeyConcepts.Select(c => c.Clone()).ToList();

        var now = clock.UtcNow;
        var expires = now.AddMinutes(limits.Value.SessionInactivityMinutes);
        var session = new Session(Guid.NewGuid(), document.Id, topic, pages, segments, concepts, mode, now, expires, document.IsSampleData);

        session.AddMessage(new Message(Guid.NewGuid(), session.Id, MessageRole.Lina,
            $"Hi, I'm Lina! I read the lecture on \"{topic.Title}\" too, but I'm still fuzzy on a few things. " +
            $"Could you explain \"{concepts[0].Title}\" to me in your own words?",
            now, MessageType.Question));

        await sessions.AddAsync(session, ct);
        document.ExtendExpiryTo(expires);
        logger.LogInformation("Session {SessionId} created for document {DocumentId} (mode {Mode})", session.Id, document.Id, mode);
        return session;
    }

    public async Task<Session> GetRequiredAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await sessions.GetAsync(sessionId, ct) ?? throw AppErrors.SessionNotFound();
        if (session.ExpiresAt <= clock.UtcNow)
        {
            await sessions.RemoveAsync(sessionId, ct);
            throw AppErrors.SessionExpired();
        }
        return session;
    }

    public async Task DeleteAsync(Guid sessionId, CancellationToken ct)
    {
        _ = await GetRequiredAsync(sessionId, ct);
        await sessions.RemoveAsync(sessionId, ct);
    }

    public async Task<Session> PauseAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await GetRequiredAsync(sessionId, ct);
        using var lease = await session.AcquireAsync(ct);
        if (session.State == SessionState.Ended) throw AppErrors.SessionEnded();
        if (session.State == SessionState.Paused) throw AppErrors.InvalidSessionState("The session is already paused.");
        session.State = SessionState.Paused;
        await TouchAsync(session, ct);
        return session;
    }

    public async Task<Session> ResumeAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await GetRequiredAsync(sessionId, ct);
        using var lease = await session.AcquireAsync(ct);
        if (session.State == SessionState.Ended) throw AppErrors.SessionEnded();
        if (session.State == SessionState.Active) throw AppErrors.InvalidSessionState("The session is not paused.");
        session.State = SessionState.Active;
        await TouchAsync(session, ct);
        return session;
    }

    public async Task<Report> EndAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await GetRequiredAsync(sessionId, ct);
        using var lease = await session.AcquireAsync(ct);
        if (session.State == SessionState.Ended && session.Report is { } existing) return existing;

        var endedAt = clock.UtcNow;
        var report = await reports.BuildFinalAsync(session, endedAt, ct);
        session.Report = report;
        session.EndedAt = endedAt;
        session.State = SessionState.Ended;
        await TouchAsync(session, ct);
        logger.LogInformation("Session {SessionId} ended", session.Id);
        return report;
    }

    public async Task<Report> GetReportAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await GetRequiredAsync(sessionId, ct);
        return session.State == SessionState.Ended && session.Report is { } final
            ? final
            : reports.BuildProvisional(session);
    }

    public async Task TouchAsync(Session session, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var expires = now.AddMinutes(limits.Value.SessionInactivityMinutes);
        session.Touch(now, expires);
        (await documents.GetAsync(session.DocumentId, ct))?.ExtendExpiryTo(expires);
    }
}