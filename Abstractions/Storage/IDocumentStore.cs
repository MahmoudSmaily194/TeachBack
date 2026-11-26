namespace TeachBack.Abstractions.Storage;

public interface IDocumentStore
{
    Task AddAsync(Document document, CancellationToken ct);
    Task<Document?> GetAsync(Guid id, CancellationToken ct);
    Task UpdateAsync(Document document, CancellationToken ct);
    Task<bool> RemoveAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Document>> GetExpiredAsync(DateTimeOffset now, CancellationToken ct);
}