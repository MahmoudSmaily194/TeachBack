
using TeachBack.Contracts;
using TeachBack.Contracts.Messages;
using TeachBack.Contracts.Reports;
using TeachBack.Contracts.Sessions;
using TeachBack.Endpoints;

namespace TeachBack.Endpoints.Sessions;

public static class SessionEndpoints
{
    public static IEndpointRouteBuilder MapSessionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/sessions").WithTags("Sessions");

        group.MapPost("", async (CreateSessionRequest request, ISessionService sessions, CancellationToken ct) =>
        {
            if (request.DocumentId == Guid.Empty) throw AppErrors.Validation("documentId is required.");
            if (request.TopicId == Guid.Empty) throw AppErrors.Validation("topicId is required.");
            if (!Enum.IsDefined(request.Mode)) throw AppErrors.Validation("mode must be 'Standard' or 'HintFirst'.");

            var session = await sessions.CreateAsync(request.DocumentId, request.TopicId, request.Mode, ct);
            return Results.Created($"/api/sessions/{session.Id}", session.ToResponse());
        })
            .WithName("CreateSession")
            .Produces<SessionResponse>(StatusCodes.Status201Created)
            .ProducesErrors(400, 404);

        group.MapGet("{sessionId:guid}", async (Guid sessionId, ISessionService sessions, CancellationToken ct) =>
                Results.Ok((await sessions.GetRequiredAsync(sessionId, ct)).ToResponse()))
            .WithName("GetSession")
            .Produces<SessionResponse>()
            .ProducesErrors(404, 410);

        group.MapDelete("{sessionId:guid}", async (Guid sessionId, ISessionService sessions, CancellationToken ct) =>
        {
            await sessions.DeleteAsync(sessionId, ct);
            return Results.NoContent();
        })
            .WithName("DeleteSession")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(404, 410);

        // ---- conversation ----

        group.MapPost("{sessionId:guid}/messages", async (Guid sessionId, SendMessageRequest request, ILinaService lina, CancellationToken ct) =>
        {
            RequestValidator.Validate(request);
            var result = await lina.SendMessageAsync(sessionId, request.ClientMessageId.Trim(), request.Text, ct);
            return Results.Ok(result.ToResponse());
        })
            .RequireRateLimiting("ai")
            .WithName("SendMessage")
            .Produces<SendMessageResponse>()
            .ProducesErrors(400, 404, 409, 410, 429, 502, 503, 504);

        group.MapPost("{sessionId:guid}/hint", async (Guid sessionId, ILinaService lina, CancellationToken ct) =>
                Results.Ok((await lina.RequestHintAsync(sessionId, ct)).ToResponse()))
            .RequireRateLimiting("ai")
            .WithName("RequestHint")
            .Produces<HintResponse>()
            .ProducesErrors(404, 409, 410, 429, 502, 503, 504);

        group.MapPost("{sessionId:guid}/next-concept", async (Guid sessionId, ILinaService lina, CancellationToken ct) =>
                Results.Ok((await lina.NextConceptAsync(sessionId, ct)).ToResponse()))
            .WithName("NextConcept")
            .Produces<NextConceptResponse>()
            .ProducesErrors(404, 409, 410);

        // ---- session controls ----

        group.MapPost("{sessionId:guid}/pause", async (Guid sessionId, ISessionService sessions, CancellationToken ct) =>
                Results.Ok((await sessions.PauseAsync(sessionId, ct)).ToResponse()))
            .WithName("PauseSession")
            .Produces<SessionResponse>()
            .ProducesErrors(404, 409, 410);

        group.MapPost("{sessionId:guid}/resume", async (Guid sessionId, ISessionService sessions, CancellationToken ct) =>
                Results.Ok((await sessions.ResumeAsync(sessionId, ct)).ToResponse()))
            .WithName("ResumeSession")
            .Produces<SessionResponse>()
            .ProducesErrors(404, 409, 410);

        // ---- progress and reports ----

        group.MapGet("{sessionId:guid}/checklist", async (Guid sessionId, ISessionService sessions, CancellationToken ct) =>
                Results.Ok((await sessions.GetRequiredAsync(sessionId, ct)).ToChecklist()))
            .WithName("GetChecklist")
            .Produces<ChecklistResponse>()
            .ProducesErrors(404, 410);

        group.MapPost("{sessionId:guid}/end", async (Guid sessionId, ISessionService sessions, CancellationToken ct) =>
                Results.Ok((await sessions.EndAsync(sessionId, ct)).ToResponse()))
            .RequireRateLimiting("ai")
            .WithName("EndSession")
            .Produces<ReportResponse>()
            .ProducesErrors(404, 410, 429);

        group.MapGet("{sessionId:guid}/report", async (Guid sessionId, ISessionService sessions, CancellationToken ct) =>
                Results.Ok((await sessions.GetReportAsync(sessionId, ct)).ToResponse()))
            .WithName("GetReport")
            .Produces<ReportResponse>()
            .ProducesErrors(404, 410);

        return app;
    }
}