using System.Diagnostics;
using TeachBack.Services.Llm;

namespace TeachBack.Services.Llm;

public sealed class LlmGateway(
    ILlmClient client,
    [FromKeyedServices(LlmClientKeys.Demo)] ILlmClient demoClient,
    IOptions<LlmOptions> options,
    ILogger<LlmGateway> logger) : ILlmGateway
{
    public async Task<LlmResponse> CompleteTextAsync(LlmRequest request, Session? session, CancellationToken ct)
    {
        var llm = options.Value;
        var selected = session?.IsSampleData == true ? demoClient : client;
        var transientRetries = 0;

        while (true)
        {
            ct.ThrowIfCancellationRequested();
            if (session is not null && !session.TryReserveAiCall(llm.MaxCallsPerSession))
            {
                throw AppErrors.AiCallLimitReached();
            }

            var stopwatch = Stopwatch.StartNew();
            try
            {
                var response = await selected.CompleteAsync(request with { SessionId = session?.Id }, ct);
                logger.LogInformation(
                    "LLM call succeeded. Provider={Provider} Model={Model} Operation={Operation} DurationMs={DurationMs} InputTokens={InputTokens} OutputTokens={OutputTokens}",
                    response.Provider, response.Model, request.Operation, stopwatch.ElapsedMilliseconds,
                    response.InputTokens, response.OutputTokens);
                return response;
            }
            catch (LlmTransientException ex) when (transientRetries < llm.MaxTransientRetries)
            {
                transientRetries++;
                logger.LogWarning("Transient LLM failure ({Reason}); retrying. Operation={Operation} Retry={Retry}",
                    ex.GetType().Name, request.Operation, transientRetries);
                await Task.Delay(TimeSpan.FromMilliseconds(500), ct);
            }
            catch (LlmException ex)
            {
                logger.LogError("LLM call failed. Operation={Operation} Failure={Failure} DurationMs={DurationMs}",
                    request.Operation, ex.GetType().Name, stopwatch.ElapsedMilliseconds);
                throw Map(ex);
            }
        }
    }

    public async Task<T> CompleteJsonAsync<T>(LlmRequest request, Session? session, Func<string, T> parseAndValidate, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            var response = await CompleteTextAsync(request, session, ct);
            try
            {
                return parseAndValidate(response.Text);
            }
            catch (MalformedAiResponseException ex)
            {
                logger.LogWarning("Malformed AI response. Operation={Operation} Attempt={Attempt} Reason={Reason}",
                    request.Operation, attempt + 1, ex.Message);
                if (attempt >= options.Value.MaxMalformedRetries) throw AppErrors.AiMalformedResponse();
            }
        }
    }

    private static AppException Map(LlmException ex) => ex switch
    {
        LlmTimeoutException => AppErrors.AiTimeout(),
        LlmRateLimitedException => AppErrors.AiRateLimited(),
        LlmConfigurationException => AppErrors.AiNotConfigured(),
        _ => AppErrors.AiUnavailable()
    };
}