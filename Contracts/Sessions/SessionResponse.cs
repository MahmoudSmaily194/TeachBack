using TeachBack.Contracts.Messages;
using TeachBack.Contracts.Topics;
using TeachBack.Contracts.Messages;
using TeachBack.Contracts.Sessions;
using TeachBack.Contracts.Topics;

namespace TeachBack.Contracts.Sessions;

public sealed record SessionResponse(
    Guid Id,
    Guid DocumentId,
    TopicResponse Topic,
    SessionState State,
    SessionMode Mode,
    int CurrentConceptIndex,
    int HintCount,
    int AiCallCount,
    int MessageCount,
    IReadOnlyList<MessageResponse> Messages,
    ChecklistResponse Checklist,
    DateTimeOffset CreatedAt,
    DateTimeOffset LastActivityAt,
    DateTimeOffset ExpiresAt,
    bool IsSampleData);