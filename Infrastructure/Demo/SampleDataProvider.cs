using TeachBack.Infrastructure.Demo;

namespace TeachBack.Infrastructure.Demo;

public sealed class SampleDataProvider(IOptions<DemoOptions> options) : IDemoDataProvider
{
    private readonly Lazy<SampleLectureFile> _lecture =
        new(() => SampleDataFiles.Load<SampleLectureFile>(options.Value, "SampleLecture.json"));
    private readonly Lazy<SampleTopicsFile> _topics =
        new(() => SampleDataFiles.Load<SampleTopicsFile>(options.Value, "SampleTopics.json"));

    public DemoLecture GetLecture() =>
        new(_lecture.Value.Title, _lecture.Value.Pages.Select(p => new DocumentPage(p.PageNumber, p.Text)).ToList());

    public IReadOnlyList<Topic> BuildTopics(Guid documentId, IReadOnlyList<ExtractedTextSegment> segments)
    {
        var index = segments.ToDictionary(s => s.Id);
        return _topics.Value.Topics.Select(t => new Topic
        {
            Id = t.Id,
            DocumentId = documentId,
            Title = t.Title,
            Description = t.Description,
            StartPage = t.StartPage,
            EndPage = t.EndPage,
            KeyConcepts = t.KeyConcepts.Select((c, i) => new Concept
            {
                Id = c.Id,
                TopicId = t.Id,
                Position = i,
                Title = c.Title,
                Description = c.Description,
                SegmentIds = c.SegmentIds,
                PageNumber = c.SegmentIds.Min(id => index.TryGetValue(id, out var s)
                    ? s.PageNumber
                    : throw new InvalidOperationException($"Sample data references unknown segment '{id}'."))
            }).ToList()
        }).ToList();
    }
}