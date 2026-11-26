namespace TeachBack.Services.Sessions;

public interface ISessionService
{
    Task<Session> CreateAsync(Guid documentId, Guid topicId, SessionMode mode, CancellationToken ct);
    Task<Session> GetRequiredAsync(Guid sessionId, CancellationToken ct);
    Task DeleteAsync(Guid sessionId, CancellationToken ct);
    Task<Session> PauseAsync(Guid sessionId, CancellationToken ct);
    Task<Session> ResumeAsync(Guid sessionId, CancellationToken ct);
    Task<Report> EndAsync(Guid sessionId, CancellationToken ct);
    Task<Report> GetReportAsync(Guid sessionId, CancellationToken ct);
    /// <summary>Records activity: extends the session and its document lifetime.</summary>
    Task TouchAsync(Session session, CancellationToken ct);
}