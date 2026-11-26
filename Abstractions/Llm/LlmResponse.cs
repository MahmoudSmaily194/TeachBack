namespace TeachBack.Abstractions.Llm;

public sealed record LlmResponse(
    string Text,
    string Provider,
    string Model,
    int? InputTokens,
    int? OutputTokens,
    TimeSpan Duration,
    bool IsSampleData = false);