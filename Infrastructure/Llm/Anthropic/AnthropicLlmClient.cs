using System.Diagnostics;
using System.Net;
using TeachBack.Infrastructure.Llm.Anthropic;

namespace TeachBack.Infrastructure.Llm.Anthropic;

public sealed class AnthropicLlmClient(
    HttpClient http,
    IOptions<AnthropicOptions> anthropicOptions,
    IOptions<LlmOptions> llmOptions,
    ILogger<AnthropicLlmClient> logger) : ILlmClient
{
    public async Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken)
    {
        var options = anthropicOptions.Value;
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new LlmConfigurationException("The Anthropic API key is not configured.");
        }

        var model = AnthropicResponseMapper.ResolveModel(options, request.Operation);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(llmOptions.Value.TimeoutSeconds));
        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "v1/messages")
            {
                Content = JsonContent.Create(AnthropicResponseMapper.BuildBody(model, request))
            };
            httpRequest.Headers.Add("x-api-key", options.ApiKey);
            httpRequest.Headers.Add("anthropic-version", options.ApiVersion);

            using var response = await http.SendAsync(httpRequest, timeoutCts.Token);
            var body = await response.Content.ReadAsStringAsync(timeoutCts.Token);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Anthropic returned HTTP {StatusCode} for operation {Operation}",
                    (int)response.StatusCode, request.Operation);
                throw MapStatus(response.StatusCode);
            }

            return AnthropicResponseMapper.Parse(body, model, stopwatch.Elapsed);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new LlmTimeoutException("The AI provider did not respond in time.");
        }
        catch (HttpRequestException ex)
        {
            throw new LlmTransientException("Network failure while calling the AI provider.", ex);
        }
    }

    private static LlmException MapStatus(HttpStatusCode status) => (int)status switch
    {
        401 or 403 => new LlmConfigurationException("The AI provider rejected the credentials."),
        429 => new LlmRateLimitedException("The AI provider rate limit was hit."),
        408 or 500 or 502 or 503 or 504 or 529 => new LlmTransientException("The AI provider is temporarily unavailable."),
        _ => new LlmUnavailableException($"The AI provider rejected the request (HTTP {(int)status}).")
    };
}