using TeachBack.Services.Documents;
using TeachBack.Services.Llm;
using TeachBack.Services.Topics;

namespace TeachBack.Services.Topics;

public sealed class TopicExtractionService(
    IDocumentProcessingService documentService,
    ILlmGateway gateway,
    PromptLibrary prompts,
    IClock clock,
    IOptions<LimitsOptions> limits,
    IOptions<LlmOptions> llm,
    ILogger<TopicExtractionService> logger) : ITopicExtractionService
{
    private sealed record TopicExtractionDto(List<TopicDto>? Topics);
    private sealed record TopicDto(string? Title, string? Description, int? StartPage, int? EndPage, List<ConceptDto>? KeyConcepts);
    private sealed record ConceptDto(string? Title, string? Description, List<string>? SegmentIds);

    public async Task<IReadOnlyList<Topic>> GetTopicsAsync(Guid documentId, CancellationToken ct)
    {
        var document = await documentService.GetAsync(documentId, ct);
        document.ExtendExpiryTo(clock.UtcNow.AddMinutes(limits.Value.DocumentLifetimeMinutes));
        if (document.Topics is { } cached) return cached;

        await document.TopicLock.WaitAsync(ct);
        try
        {
            if (document.Topics is { } cachedAfterWait) return cachedAfterWait;

            var userMessage =
                $"The lecture has {document.PageCount} pages. Extract the topics.\n<lecture_segments>\n" +
                PromptContextBuilder.RenderSegments(document.Segments, int.MaxValue) +
                "</lecture_segments>";

            var request = new LlmRequest(LlmOperation.TopicExtraction, prompts.Get(PromptNames.TopicExtraction),
                [new LlmMessage(LlmRole.User, userMessage)], llm.Value.MaxOutputTokens);

            var topics = await gateway.CompleteJsonAsync(request, null, text => ParseAndValidate(text, document), ct);
            document.Topics = topics;
            logger.LogInformation("Extracted {Count} topics for document {DocumentId}", topics.Count, document.Id);
            return topics;
        }
        finally
        {
            document.TopicLock.Release();
        }
    }

    private static IReadOnlyList<Topic> ParseAndValidate(string text, Document document)
    {
        var dto = JsonResponseParser.Parse<TopicExtractionDto>(text);
        if (dto.Topics is null || dto.Topics.Count is < 3 or > 6)
            throw new MalformedAiResponseException("Topic count must be between 3 and 6.");

        var segmentIndex = document.Segments.ToDictionary(s => s.Id);
        var topics = new List<Topic>();

        foreach (var t in dto.Topics)
        {
            if (string.IsNullOrWhiteSpace(t.Title) || string.IsNullOrWhiteSpace(t.Description))
                throw new MalformedAiResponseException("Topic title/description missing.");
            if (t.StartPage is not { } start || t.EndPage is not { } end ||
                start < 1 || end > document.PageCount || start > end)
                throw new MalformedAiResponseException("Invalid topic page range.");
            if (t.KeyConcepts is null || t.KeyConcepts.Count is < 3 or > 6)
                throw new MalformedAiResponseException("Each topic needs 3 to 6 key concepts.");

            var topicId = Guid.NewGuid();
            var concepts = new List<Concept>();

            for (var i = 0; i < t.KeyConcepts.Count; i++)
            {
                var c = t.KeyConcepts[i];
                if (string.IsNullOrWhiteSpace(c.Title)) throw new MalformedAiResponseException("Concept title missing.");
                var ids = c.SegmentIds?.Select(s => s.Trim()).Distinct().ToList();
                if (ids is null || ids.Count == 0 || ids.Count > 5)
                    throw new MalformedAiResponseException("Concept needs 1 to 5 segment references.");

                var pages = new List<int>();
                foreach (var id in ids)
                {
                    if (!segmentIndex.TryGetValue(id, out var segment) || segment.PageNumber < start || segment.PageNumber > end)
                        throw new MalformedAiResponseException("Concept references an unknown or out-of-range segment.");
                    pages.Add(segment.PageNumber);
                }

                concepts.Add(new Concept
                {
                    Id = Guid.NewGuid(),
                    TopicId = topicId,
                    Position = i,
                    Title = c.Title.Trim(),
                    Description = (c.Description ?? string.Empty).Trim(),
                    SegmentIds = ids,
                    PageNumber = pages.Min()
                });
            }

            topics.Add(new Topic
            {
                Id = topicId,
                DocumentId = document.Id,
                Title = t.Title.Trim(),
                Description = t.Description.Trim(),
                StartPage = start,
                EndPage = end,
                KeyConcepts = concepts
            });
        }
        return topics;
    }
}