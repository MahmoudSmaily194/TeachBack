namespace TeachBack.Domain.Documents;

public sealed record DocumentPage(int PageNumber, string Text);

/// <summary>An uploaded lecture: extracted text only. The original PDF is never stored.</summary>
public sealed class Document
{
    private readonly object _gate = new();
    private DateTimeOffset _expiresAt;
    private IReadOnlyList<Topic>? _topics;

    public Document(Guid id, string fileName, long sizeBytes, int pageCount, int totalCharacters,
        DateTimeOffset createdAt, DateTimeOffset expiresAt, IReadOnlyList<DocumentPage> pages,
        IReadOnlyList<ExtractedTextSegment> segments, bool isSampleData)
    {
        Id = id; FileName = fileName; SizeBytes = sizeBytes; PageCount = pageCount;
        TotalCharacters = totalCharacters; CreatedAt = createdAt; _expiresAt = expiresAt;
        Pages = pages; Segments = segments; IsSampleData = isSampleData;
    }

    public Guid Id { get; }
    public string FileName { get; }
    public long SizeBytes { get; }
    public int PageCount { get; }
    public int TotalCharacters { get; }
    public DateTimeOffset CreatedAt { get; }
    public IReadOnlyList<DocumentPage> Pages { get; }
    public IReadOnlyList<ExtractedTextSegment> Segments { get; }
    public bool IsSampleData { get; }

    public DateTimeOffset ExpiresAt { get { lock (_gate) return _expiresAt; } }

    public void ExtendExpiryTo(DateTimeOffset value)
    {
        lock (_gate) { if (value > _expiresAt) _expiresAt = value; }
    }

    /// <summary>Cached topics (null until extracted).</summary>
    public IReadOnlyList<Topic>? Topics
    {
        get => Volatile.Read(ref _topics);
        set => Volatile.Write(ref _topics, value);
    }

    /// <summary>Ensures only one topic extraction runs per document at a time.</summary>
    public SemaphoreSlim TopicLock { get; } = new(1, 1);
}