using System.Diagnostics;
using System.Net;
using TeachBack.Infrastructure.Llm.Gemini;

namespace TeachBack.Infrastructure.Llm.Gemini;

public sealed class GeminiLlmClient(
    HttpClient http,
    IOptions<GeminiOptions> geminiOptions,
    IOptions<LlmOptions> llmOptions,
    ILogger<GeminiLlmClient> logger) : ILlmClient
{
    public async Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken)
    {
        var options = geminiOptions.Value;
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new LlmConfigurationException("The Gemini API key is not configured.");
        }

        var model = GeminiMapper.ResolveModel(options, request.Operation);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(llmOptions.Value.TimeoutSeconds));
        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"v1beta/models/{model}:generateContent")
            {
                Content = JsonContent.Create(GeminiMapper.BuildBody(options, request))
            };
            httpRequest.Headers.Add("x-goog-api-key", options.ApiKey);

            using var response = await http.SendAsync(httpRequest, timeoutCts.Token);
            var body = await response.Content.ReadAsStringAsync(timeoutCts.Token);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Gemini returned HTTP {StatusCode} for operation {Operation}",
                    (int)response.StatusCode, request.Operation);
                throw MapStatus(response.StatusCode, body);
            }

            return GeminiMapper.Parse(body, model, stopwatch.Elapsed);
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

    private static LlmException MapStatus(HttpStatusCode status, string body) => (int)status switch
    {
        // Gemini reports an invalid key as HTTP 400 with API_KEY_INVALID.
        400 when body.Contains("API_KEY_INVALID", StringComparison.OrdinalIgnoreCase) =>
            new LlmConfigurationException("The AI provider rejected the API key."),
        401 or 403 => new LlmConfigurationException("The AI provider rejected the credentials."),
        429 => new LlmRateLimitedException("The AI provider rate limit was hit."),
        408 or 500 or 502 or 503 or 504 => new LlmTransientException("The AI provider is temporarily unavailable."),
        _ => new LlmUnavailableException($"The AI provider rejected the request (HTTP {(int)status}).")
    };
}