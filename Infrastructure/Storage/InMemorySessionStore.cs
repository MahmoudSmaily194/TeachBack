using System.Collections.Concurrent;

namespace TeachBack.Infrastructure.Storage;

public sealed class InMemorySessionStore : ISessionStore
{
    private readonly ConcurrentDictionary<Guid, Session> _sessions = new();

    public Task AddAsync(Session session, CancellationToken ct)
    {
        _sessions[session.Id] = session;
        return Task.CompletedTask;
    }

    public Task<Session?> GetAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(_sessions.TryGetValue(id, out var s) ? s : null);

    public Task UpdateAsync(Session session, CancellationToken ct)
    {
        _sessions[session.Id] = session;
        return Task.CompletedTask;
    }

    public Task<bool> RemoveAsync(Guid id, CancellationToken ct) => Task.FromResult(_sessions.TryRemove(id, out _));

    public Task<int> RemoveByDocumentAsync(Guid documentId, CancellationToken ct)
    {
        var removed = 0;
        foreach (var session in _sessions.Values.Where(s => s.DocumentId == documentId))
        {
            if (_sessions.TryRemove(session.Id, out _)) removed++;
        }
        return Task.FromResult(removed);
    }

    public Task<IReadOnlyList<Session>> GetExpiredAsync(DateTimeOffset now, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Session>>(_sessions.Values.Where(s => s.ExpiresAt <= now).ToList());
}