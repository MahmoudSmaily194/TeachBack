namespace TeachBack.Services.Topics;

public interface ITopicExtractionService
{
    Task<IReadOnlyList<Topic>> GetTopicsAsync(Guid documentId, CancellationToken ct);
}