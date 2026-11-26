
using TeachBack.Contracts;

namespace TeachBack.Endpoints;

public static class EndpointConventions
{
    /// <summary>Documents the standard error body for the given status codes in OpenAPI.</summary>
    public static RouteHandlerBuilder ProducesErrors(this RouteHandlerBuilder builder, params int[] statusCodes)
    {
        foreach (var code in statusCodes) builder.Produces<ErrorResponse>(code);
        return builder;
    }
}