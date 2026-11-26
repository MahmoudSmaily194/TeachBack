namespace TeachBack.Abstractions.Storage;

public interface ISessionStore
{
    Task AddAsync(Session session, CancellationToken ct);
    Task<Session?> GetAsync(Guid id, CancellationToken ct);
    Task UpdateAsync(Session session, CancellationToken ct);
    Task<bool> RemoveAsync(Guid id, CancellationToken ct);
    Task<int> RemoveByDocumentAsync(Guid documentId, CancellationToken ct);
    Task<IReadOnlyList<Session>> GetExpiredAsync(DateTimeOffset now, CancellationToken ct);
}