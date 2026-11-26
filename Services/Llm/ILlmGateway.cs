namespace TeachBack.Services.Llm;

public interface ILlmGateway
{
    /// <summary>One logical call: counts every attempt against the session limit and retries transient failures once.</summary>
    Task<LlmResponse> CompleteTextAsync(LlmRequest request, Session? session, CancellationToken ct);

    /// <summary>Calls the LLM and runs <paramref name="parseAndValidate"/>; malformed output gets one counted retry.</summary>
    Task<T> CompleteJsonAsync<T>(LlmRequest request, Session? session, Func<string, T> parseAndValidate, CancellationToken ct);
}