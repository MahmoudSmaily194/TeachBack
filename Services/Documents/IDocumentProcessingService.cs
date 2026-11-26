namespace TeachBack.Services.Documents;

public interface IDocumentProcessingService
{
    Task<Document> ProcessUploadAsync(string fileName, long declaredLength, Stream content, CancellationToken ct);
    Task<Document> RegisterAsync(string fileName, long sizeBytes, IReadOnlyList<DocumentPage> pages, bool isSampleData, CancellationToken ct);
    Task<Document> GetAsync(Guid documentId, CancellationToken ct);
    Task DeleteAsync(Guid documentId, CancellationToken ct);
}