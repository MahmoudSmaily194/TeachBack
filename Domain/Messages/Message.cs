namespace TeachBack.Domain.Messages;

public sealed record Message(Guid Id, Guid SessionId, MessageRole Role, string Text, DateTimeOffset CreatedAt, MessageType Type);

/// <summary>Stored per client message id so repeated requests return the same result (idempotency).</summary>
public sealed record MessageExchange(Message Student, Message Lina, bool EvaluationFailed);