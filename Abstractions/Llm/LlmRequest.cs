namespace TeachBack.Abstractions.Llm;

public enum LlmOperation { TopicExtraction, LinaConversation, HintGeneration, ConceptEvaluation, FinalReview }

public enum LlmRole { User, Assistant }

public sealed record LlmMessage(LlmRole Role, string Content);

public sealed record LlmRequest(
    LlmOperation Operation,
    string SystemPrompt,
    IReadOnlyList<LlmMessage> Messages,
    int MaxOutputTokens,
    Guid? SessionId = null);