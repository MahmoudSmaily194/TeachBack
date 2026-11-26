namespace TeachBack.Abstractions.Llm;

public static class LlmClientKeys
{
    public const string Demo = "demo";
}

/// <summary>Provider-independent LLM boundary. Implementations must NOT retry; retries are centralized in the gateway.</summary>
public interface ILlmClient
{
    Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken);
}