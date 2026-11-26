using Microsoft.AspNetCore.Http.Features;

namespace TeachBack.Middleware;

public sealed class RequestBodyLimitMiddleware(RequestDelegate next, IOptions<LimitsOptions> limits)
{
    public Task InvokeAsync(HttpContext context)
    {
        var isMultipart = context.Request.ContentType?.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase) == true;
        var feature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();

        if (!isMultipart && feature is { IsReadOnly: false })
        {
            feature.MaxRequestBodySize = limits.Value.MaxRequestBodyBytes;
        }
        return next(context);
    }
}