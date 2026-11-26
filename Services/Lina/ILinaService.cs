namespace TeachBack.Services.Lina;

public sealed record SendMessageResult(Session Session, Message Student, Message Lina, bool EvaluationFailed, bool Replayed);
public sealed record HintResult(Session Session, Message Message);
public sealed record NextConceptResult(Session Session, Message Message);

public interface ILinaService
{
    Task<SendMessageResult> SendMessageAsync(Guid sessionId, string clientMessageId, string text, CancellationToken ct);
    Task<HintResult> RequestHintAsync(Guid sessionId, CancellationToken ct);
    Task<NextConceptResult> NextConceptAsync(Guid sessionId, CancellationToken ct);
}