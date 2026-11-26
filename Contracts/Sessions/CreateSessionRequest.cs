namespace TeachBack.Contracts.Sessions;

/// <param name="Mode">Optional: Standard (default) or HintFirst.</param>
public sealed record CreateSessionRequest(Guid DocumentId, Guid TopicId, SessionMode Mode = SessionMode.Standard);