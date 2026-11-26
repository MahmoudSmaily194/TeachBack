using Scalar.AspNetCore;
using System.Text.Json.Serialization;
using TeachBack.Endpoints.Demo;
using TeachBack.Endpoints.Documents;
using TeachBack.Endpoints.Health;
using TeachBack.Endpoints.Sessions;
using TeachBack.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Hosting-layer limit for the whole request body (the PDF upload is the largest legitimate request).
var limits = builder.Configuration.GetSection(LimitsOptions.SectionName).Get<LimitsOptions>() ?? new LimitsOptions();
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = limits.MaxUploadBytes + 1024 * 1024;
});

builder.Services.AddTeachBackOptions(builder.Configuration);
builder.Services.AddTeachBackServices(builder.Configuration);
builder.Services.AddTeachBackSecurity(builder.Configuration);
builder.Services.AddProblemDetails(); // required for parameterless UseExceptionHandler()

// Enums travel as strings ("Active", "HintFirst", ...) in both directions.
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseCors(CorsOptions.PolicyName);
app.UseRateLimiter();
app.UseMiddleware<RequestBodyLimitMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapHealthEndpoints();
app.MapDocumentEndpoints();
app.MapSessionEndpoints();
app.MapDemoEndpoints();

WarnIfAiNotConfigured(app);
app.Run();

static void WarnIfAiNotConfigured(WebApplication app)
{
    var demo = app.Services.GetRequiredService<IOptions<DemoOptions>>().Value;
    var provider = app.Services.GetRequiredService<IOptions<LlmOptions>>().Value.Provider;
    var keyPresent = provider switch
    {
        "Anthropic" => !string.IsNullOrWhiteSpace(app.Services.GetRequiredService<IOptions<AnthropicOptions>>().Value.ApiKey),
        "Gemini" => !string.IsNullOrWhiteSpace(app.Services.GetRequiredService<IOptions<GeminiOptions>>().Value.ApiKey),
        _ => false
    };

    if (demo.Enabled)
        app.Logger.LogWarning("Demo mode is ON: all AI responses are replayed sample data.");
    else if (!keyPresent)
        app.Logger.LogWarning("{Provider} API key is not configured. Run: dotnet user-secrets set \"{Provider}:ApiKey\" \"<key>\". " +
                              "Live AI calls will fail with AI_NOT_CONFIGURED until it is set; /api/demo/session still works.", provider, provider);
}