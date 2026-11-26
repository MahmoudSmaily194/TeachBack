namespace TeachBack.Domain.Sessions;

/// <summary>One learning session. Mutations must happen while holding the lease from <see cref="AcquireAsync"/>.</summary>
public sealed class Session
{
    private readonly object _gate = new();
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly List<Message> _messages = [];
    private readonly Dictionary<string, ExtractedTextSegment> _segmentIndex;
    private int _aiCallCount;
    private DateTimeOffset _lastActivityAt;
    private DateTimeOffset _expiresAt;

    public Session(Guid id, Guid documentId, Topic topic, IReadOnlyList<DocumentPage> pages,
        IReadOnlyList<ExtractedTextSegment> segments, IReadOnlyList<Concept> concepts, SessionMode mode,
        DateTimeOffset createdAt, DateTimeOffset expiresAt, bool isSampleData)
    {
        Id = id; DocumentId = documentId; Topic = topic; Pages = pages; Segments = segments;
        Concepts = concepts; Mode = mode; CreatedAt = createdAt; IsSampleData = isSampleData;
        _lastActivityAt = createdAt; _expiresAt = expiresAt;
        _segmentIndex = segments.ToDictionary(s => s.Id);
    }

    public Guid Id { get; }
    public Guid DocumentId { get; }
    public Topic Topic { get; }
    public IReadOnlyList<DocumentPage> Pages { get; }
    public IReadOnlyList<ExtractedTextSegment> Segments { get; }
    public IReadOnlyList<Concept> Concepts { get; }
    public SessionMode Mode { get; }
    public DateTimeOffset CreatedAt { get; }
    public bool IsSampleData { get; }

    public SessionState State { get; set; } = SessionState.Active;
    public int CurrentConceptIndex { get; set; }
    public int HintCount { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public Report? Report { get; set; }
    public Dictionary<string, MessageExchange> ProcessedMessages { get; } = new();
    public List<string> TechnicalErrors { get; } = [];

    public Concept CurrentConcept => Concepts[CurrentConceptIndex];
    public int AiCallCount => Volatile.Read(ref _aiCallCount);
    public DateTimeOffset LastActivityAt { get { lock (_gate) return _lastActivityAt; } }
    public DateTimeOffset ExpiresAt { get { lock (_gate) return _expiresAt; } }
    public int MessageCount { get { lock (_gate) return _messages.Count; } }

    public ExtractedTextSegment? FindSegment(string id) => _segmentIndex.GetValueOrDefault(id);

    public IReadOnlyList<Message> GetMessages() { lock (_gate) return _messages.ToArray(); }
    public void AddMessage(Message message) { lock (_gate) _messages.Add(message); }
    public void RemoveMessage(Message message) { lock (_gate) _messages.Remove(message); }

    public void Touch(DateTimeOffset now, DateTimeOffset expiresAt)
    {
        lock (_gate) { _lastActivityAt = now; _expiresAt = expiresAt; }
    }

    /// <summary>Atomically reserves one AI call. Returns false when the session limit is reached.</summary>
    public bool TryReserveAiCall(int max)
    {
        while (true)
        {
            var current = Volatile.Read(ref _aiCallCount);
            if (current >= max) return false;
            if (Interlocked.CompareExchange(ref _aiCallCount, current + 1, current) == current) return true;
        }
    }

    public async Task<SessionLease> AcquireAsync(CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        return new SessionLease(_lock);
    }
}

public readonly struct SessionLease(SemaphoreSlim semaphore) : IDisposable
{
    public void Dispose() => semaphore.Release();
}