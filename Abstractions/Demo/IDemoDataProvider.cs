namespace TeachBack.Abstractions.Demo;

public sealed record DemoLecture(string Title, IReadOnlyList<DocumentPage> Pages);

public interface IDemoDataProvider
{
    DemoLecture GetLecture();

    /// <summary>Builds the predefined topics, resolving concept pages from the document's real segments.</summary>
    IReadOnlyList<Topic> BuildTopics(Guid documentId, IReadOnlyList<ExtractedTextSegment> segments);
}