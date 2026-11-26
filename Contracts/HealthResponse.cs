namespace TeachBack.Contracts;

public sealed record HealthResponse(
    string Status,
    string AiProvider,
    bool AiConfigured,
    bool DemoMode,
    DateTimeOffset Timestamp,
    IReadOnlyDictionary<string, string> Services);