using Microsoft.AspNetCore.Mvc;
using TeachBack.Contracts;
using TeachBack.Contracts.Documents;
using TeachBack.Contracts.Topics;
using TeachBack.Endpoints;

namespace TeachBack.Endpoints.Documents;

public static class DocumentEndpoints
{
    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/documents").WithTags("Documents");

        group.MapPost("", async ([FromForm] UploadDocumentRequest request, IDocumentProcessingService service, CancellationToken ct) =>
        {
            if (request.File is null)
                throw AppErrors.Validation("A multipart form field named 'file' is required.");

            await using var stream = request.File.OpenReadStream();
            var document = await service.ProcessUploadAsync(request.File.FileName, request.File.Length, stream, ct);
            return Results.Created($"/api/documents/{document.Id}", document.ToResponse());
        })
            .DisableAntiforgery()
            .RequireRateLimiting("upload")
            .WithName("UploadDocument")
            .Accepts<UploadDocumentRequest>("multipart/form-data")
            .Produces<DocumentResponse>(StatusCodes.Status201Created)
            .ProducesErrors(400, 413, 422, 429);

        group.MapGet("{documentId:guid}", async (Guid documentId, IDocumentProcessingService service, CancellationToken ct) =>
                Results.Ok((await service.GetAsync(documentId, ct)).ToResponse()))
            .WithName("GetDocument")
            .Produces<DocumentResponse>()
            .ProducesErrors(404);

        group.MapDelete("{documentId:guid}", async (Guid documentId, IDocumentProcessingService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(documentId, ct);
            return Results.NoContent();
        })
            .WithName("DeleteDocument")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(404);

        group.MapGet("{documentId:guid}/topics", async (Guid documentId, ITopicExtractionService service, CancellationToken ct) =>
        {
            var topics = await service.GetTopicsAsync(documentId, ct);
            return Results.Ok(topics.Select(t => t.ToResponse()).ToList());
        })
            .RequireRateLimiting("ai")
            .WithName("GetDocumentTopics")
            .Produces<List<TopicResponse>>()
            .ProducesErrors(404, 429, 502, 503, 504);

        return app;
    }
}