using TeachBack.Contracts.Sessions;

namespace TeachBack.Contracts.Messages;

public sealed record MessageResponse(
    Guid Id,
    MessageRole Role,
    string Text,
    MessageType Type,
    DateTimeOffset CreatedAt,
    bool IsSampleData);

public sealed record SendMessageResponse(
    MessageResponse StudentMessage,
    MessageResponse LinaMessage,
    ChecklistResponse Checklist,
    bool EvaluationFailed,
    bool AllConceptsUnderstood,
    bool Replayed,
    bool IsSampleData);

public sealed record HintResponse(MessageResponse Message, int HintCount, bool IsSampleData);

public sealed record NextConceptResponse(MessageResponse Message, int CurrentConceptIndex, ChecklistResponse Checklist);