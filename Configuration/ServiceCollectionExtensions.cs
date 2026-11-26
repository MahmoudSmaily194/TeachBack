using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using TeachBack.BackgroundServices;
using TeachBack.Infrastructure.Demo;
using TeachBack.Infrastructure.Llm.Anthropic;
using TeachBack.Infrastructure.Pdf;
using TeachBack.Infrastructure.Storage;
using TeachBack.Middleware;
using TeachBack.Infrastructure.Llm.Gemini;


namespace TeachBack.Configuration;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTeachBackOptions(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidated<LlmOptions>(config, LlmOptions.SectionName);
        services.AddValidated<AnthropicOptions>(config, AnthropicOptions.SectionName);
        services.AddValidated<LimitsOptions>(config, LimitsOptions.SectionName);
        services.AddValidated<PdfOptions>(config, PdfOptions.SectionName);
        services.AddValidated<DemoOptions>(config, DemoOptions.SectionName);
        services.AddValidated<CorsOptions>(config, CorsOptions.SectionName);
        services.AddValidated<RateLimitingOptions>(config, RateLimitingOptions.SectionName);
        services.AddValidated<GeminiOptions>(config, GeminiOptions.SectionName);
        return services;
    }

    private static void AddValidated<T>(this IServiceCollection services, IConfiguration config, string section)
        where T : class =>
        services.AddOptions<T>().Bind(config.GetSection(section)).ValidateDataAnnotations().ValidateOnStart();

    public static IServiceCollection AddTeachBackServices(this IServiceCollection services, IConfiguration config)
    {
        // Infrastructure (replaceable implementations)
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IDocumentStore, InMemoryDocumentStore>();
        services.AddSingleton<ISessionStore, InMemorySessionStore>();
        services.AddSingleton<IPdfTextExtractor, PdfPigTextExtractor>();
        services.AddSingleton<IDemoDataProvider, SampleDataProvider>();
        services.AddSingleton<PromptLibrary>();

        // LLM clients: the demo client is always available (keyed) for /api/demo/session.
        services.AddSingleton<ReplayLlmClient>();
        services.AddKeyedSingleton<ILlmClient>(LlmClientKeys.Demo, (sp, _) => sp.GetRequiredService<ReplayLlmClient>());

        if (config.GetValue<bool>("Demo:Enabled"))
        {
            services.AddSingleton<ILlmClient>(sp => sp.GetRequiredService<ReplayLlmClient>());
        }
        else
        {
            var provider = config.GetValue<string>("Llm:Provider");
            switch (provider)
            {
                case "Anthropic":
                    services.AddHttpClient<ILlmClient, AnthropicLlmClient>((sp, http) =>
                    {
                        var options = sp.GetRequiredService<IOptions<AnthropicOptions>>().Value;
                        http.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
                        http.Timeout = Timeout.InfiniteTimeSpan; // timeouts are enforced per request in the client
                    });
                    break;

                case "Gemini":
                    services.AddHttpClient<ILlmClient, GeminiLlmClient>((sp, http) =>
                    {
                        var options = sp.GetRequiredService<IOptions<GeminiOptions>>().Value;
                        http.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
                        http.Timeout = Timeout.InfiniteTimeSpan; // timeouts are enforced per request in the client
                    });
                    break;
                // case "OpenAI": register another ILlmClient implementation here.
                default:
                    throw new InvalidOperationException(
                        $"Unsupported Llm:Provider '{provider}'. Supported providers: Anthropic, Gemini.");
            }

        }

        // Application services
        services.AddScoped<ILlmGateway, LlmGateway>();
        services.AddScoped<IDocumentProcessingService, DocumentProcessingService>();
        services.AddScoped<ITopicExtractionService, TopicExtractionService>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<ILinaService, LinaService>();
        services.AddScoped<IConceptEvaluationService, ConceptEvaluationService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IDemoSessionService, DemoSessionService>();

        services.AddHostedService<ExpiryCleanupService>();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        return services;
    }

    public static IServiceCollection AddTeachBackSecurity(this IServiceCollection services, IConfiguration config)
    {
        // CORS: explicit origins only.
        var cors = config.GetSection(CorsOptions.SectionName).Get<CorsOptions>();
        if (cors is null || cors.AllowedOrigins.Length == 0)
        {
            throw new InvalidOperationException("Configuration error: Cors:AllowedOrigins must list at least one frontend origin.");
        }

        services.AddCors(options => options.AddPolicy(CorsOptions.PolicyName, policy => policy
            .WithOrigins(cors.AllowedOrigins)
            .WithMethods("GET", "POST", "DELETE")
            .AllowAnyHeader()
            .WithExposedHeaders("X-Request-Id")));

        // Multipart limit (the endpoint also carries a request-size limit).
        services.AddOptions<FormOptions>().Configure<IOptions<LimitsOptions>>((form, limits) =>
            form.MultipartBodyLengthLimit = limits.Value.MaxUploadBytes + 1024 * 1024);

        // Rate limiting, configured through the options pattern.
        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<RateLimitingOptions>>((limiter, rl) =>
        {
            var settings = rl.Value;
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = async (context, ct) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
                }
                var error = AppErrors.RateLimited();
                await ErrorResponseWriter.WriteAsync(context.HttpContext, error.StatusCode, error.Code, error.Message, ct);
            };

            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                Fixed("general", ctx, settings.GeneralPerMinute));
            limiter.AddPolicy("upload", ctx => Fixed("upload", ctx, settings.UploadPerMinute));
            limiter.AddPolicy("ai", ctx => Fixed("ai", ctx, settings.AiPerMinute));
        });

        return services;
    }

    private static RateLimitPartition<string> Fixed(string policy, HttpContext ctx, int permits) =>
        RateLimitPartition.GetFixedWindowLimiter(
            $"{policy}:{ctx.Connection.RemoteIpAddress}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permits,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
}