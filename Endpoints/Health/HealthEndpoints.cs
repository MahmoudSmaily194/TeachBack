
using TeachBack.Contracts;

namespace TeachBack.Endpoints.Health;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/health", (IOptions<LlmOptions> llm, IOptions<AnthropicOptions> anthropic,
                IOptions<GeminiOptions> gemini, IOptions<DemoOptions> demo, IClock clock) =>
        {
            var provider = llm.Value.Provider;
            var keyPresent = provider switch
            {
                "Anthropic" => !string.IsNullOrWhiteSpace(anthropic.Value.ApiKey),
                "Gemini" => !string.IsNullOrWhiteSpace(gemini.Value.ApiKey),
                _ => false
            };
            var configured = demo.Value.Enabled || keyPresent;

            return Results.Ok(new HealthResponse(
                configured ? "Healthy" : "Degraded",
                demo.Value.Enabled ? "Demo" : provider,
                configured, demo.Value.Enabled, clock.UtcNow,
                new Dictionary<string, string> { ["api"] = "ok", ["storage"] = "in-memory", ["pdf"] = "ok" }));
        })
            .WithName("GetHealth").WithTags("Health")
            .Produces<HealthResponse>();
        return app;
    }
}