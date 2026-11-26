using System.Text.Json;

namespace TeachBack.Infrastructure.Demo;

internal sealed record SampleLectureFile(string Title, List<SamplePage> Pages);
internal sealed record SamplePage(int PageNumber, string Text);
internal sealed record SampleTopicsFile(List<SampleTopic> Topics);
internal sealed record SampleTopic(Guid Id, string Title, string Description, int StartPage, int EndPage, List<SampleConcept> KeyConcepts);
internal sealed record SampleConcept(Guid Id, string Title, string Description, List<string> SegmentIds);

internal sealed class SampleAiResponsesFile
{
    public List<string> LinaQuestions { get; set; } = [];
    public List<string> Hints { get; set; } = [];
    public List<JsonElement> EvaluationSteps { get; set; } = [];
    public JsonElement FinalReview { get; set; }
}

internal static class SampleDataFiles
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static T Load<T>(DemoOptions options, string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, options.SampleDataPath, fileName);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"Demo sample file not found: {path}");
        }
        return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json)
               ?? throw new InvalidOperationException($"Demo sample file is empty: {fileName}");
    }
}