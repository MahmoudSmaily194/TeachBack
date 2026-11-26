using System.Diagnostics;

namespace TeachBack.Middleware;

/// <summary>Logs method, path, status and duration. Never logs bodies or query strings.</summary>
public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = context.TraceIdentifier;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Request-Id"] = requestId;
            return Task.CompletedTask;
        });

        using var scope = logger.BeginScope(new Dictionary<string, object> { ["RequestId"] = requestId });
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await next(context);
        }
        finally
        {
            stopwatch.Stop();
            logger.LogInformation("HTTP {Method} {Path} -> {StatusCode} in {ElapsedMs} ms (endpoint: {Endpoint})",
                context.Request.Method, context.Request.Path.Value, context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds, context.GetEndpoint()?.DisplayName ?? "-");
        }
    }
}