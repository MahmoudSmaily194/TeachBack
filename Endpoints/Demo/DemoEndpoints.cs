
using TeachBack.Contracts;
using TeachBack.Contracts.Sessions;

namespace TeachBack.Endpoints.Demo;

public static class DemoEndpoints
{
    public static IEndpointRouteBuilder MapDemoEndpoints(this IEndpointRouteBuilder app)
    {
        // Optional query string: /api/demo/session?mode=HintFirst
        app.MapPost("/api/demo/session", async (IDemoSessionService demo, CancellationToken ct, SessionMode mode = SessionMode.Standard) =>
        {
            var result = await demo.CreateAsync(mode, ct);
            var topics = (result.Document.Topics ?? []).Select(t => t.ToResponse()).ToList();

            var response = new DemoSessionResponse(
                result.Document.ToResponse(),
                topics,
                result.Session.ToResponse(),
                "Sample data: this lecture and Lina's replies are predefined, not live AI output.");

            return Results.Created($"/api/sessions/{result.Session.Id}", response);
        })
            .WithName("CreateDemoSession").WithTags("Demo")
            .Produces<DemoSessionResponse>(StatusCodes.Status201Created)
            .ProducesErrors(400);

        return app;
    }
}