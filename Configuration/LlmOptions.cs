namespace TeachBack.Configuration;

public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    [Required] public string Provider { get; set; } = "Anthropic";
    [Range(1, 300)] public int TimeoutSeconds { get; set; } = 20;
    /// <summary>Budget for session-level prompts (Lina, hints, evaluation). Topic extraction is bounded by Pdf:MaxExtractedCharacters.</summary>
    [Range(1000, 200000)] public int MaxInputTokens { get; set; } = 12000;
    [Range(100, 16000)] public int MaxOutputTokens { get; set; } = 3000;
    [Range(0, 3)] public int MaxTransientRetries { get; set; } = 1;
    [Range(0, 3)] public int MaxMalformedRetries { get; set; } = 1;
    [Range(1, 1000)] public int MaxCallsPerSession { get; set; } = 50;
}