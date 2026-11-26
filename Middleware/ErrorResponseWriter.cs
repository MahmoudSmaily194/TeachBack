
using TeachBack.Contracts;

namespace TeachBack.Middleware;

public static class ErrorResponseWriter
{
    public static async Task WriteAsync(HttpContext context, int status, string code, string message, CancellationToken ct)
    {
        if (context.Response.HasStarted) return;
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(
            new ErrorResponse(new ErrorBody(code, message, context.TraceIdentifier)), ct);
    }
}