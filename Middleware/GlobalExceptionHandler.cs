using Microsoft.AspNetCore.Diagnostics;
using TeachBack.Middleware;

namespace TeachBack.Middleware;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = 499;
            return true;
        }

        var (status, code, message) = exception switch
        {
            AppException app => (app.StatusCode, app.Code, app.Message),
            BadHttpRequestException { StatusCode: 413 } => Map(AppErrors.FileTooLarge(25 * 1024 * 1024)),
            InvalidDataException => Map(AppErrors.FileTooLarge(25 * 1024 * 1024)),
            BadHttpRequestException => Map(AppErrors.Validation("The request was malformed.")),
            System.Text.Json.JsonException => Map(AppErrors.Validation("The request body is not valid JSON.")),
            _ => Map(AppErrors.Internal())
        };

        if (exception is AppException)
        {
            logger.LogInformation("Request failed with {Code} ({Status})", code, status);
        }
        else
        {
            logger.LogError(exception, "Unhandled exception ({ExceptionType})", exception.GetType().Name);
        }

        await ErrorResponseWriter.WriteAsync(context, status, code, message, ct);
        return true;
    }

    private static (int, string, string) Map(AppException e) => (e.StatusCode, e.Code, e.Message);
}