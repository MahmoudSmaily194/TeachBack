using System.Collections.Concurrent;

namespace TeachBack.Infrastructure.Storage;

public sealed class InMemoryDocumentStore : IDocumentStore
{
    private readonly ConcurrentDictionary<Guid, Document> _documents = new();

    public Task AddAsync(Document document, CancellationToken ct)
    {
        _documents[document.Id] = document;
        return Task.CompletedTask;
    }

    public Task<Document?> GetAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(_documents.TryGetValue(id, out var d) ? d : null);

    public Task UpdateAsync(Document document, CancellationToken ct)
    {
        _documents[document.Id] = document;
        return Task.CompletedTask;
    }

    public Task<bool> RemoveAsync(Guid id, CancellationToken ct) => Task.FromResult(_documents.TryRemove(id, out _));

    public Task<IReadOnlyList<Document>> GetExpiredAsync(DateTimeOffset now, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Document>>(_documents.Values.Where(d => d.ExpiresAt <= now).ToList());
}