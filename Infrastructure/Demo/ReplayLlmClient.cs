using System.Collections.Concurrent;
using System.Text.Json;
using TeachBack.Infrastructure.Demo;

namespace TeachBack.Infrastructure.Demo;

/// <summary>Offline ILlmClient that replays predefined sample responses. Every response is flagged IsSampleData.</summary>
public sealed class ReplayLlmClient(IOptions<DemoOptions> options) : ILlmClient
{
    private readonly Lazy<SampleAiResponsesFile> _data =
        new(() => SampleDataFiles.Load<SampleAiResponsesFile>(options.Value, "SampleAiResponses.json"));
    private readonly ConcurrentDictionary<(Guid Session, LlmOperation Operation), int> _counters = new();

    public Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken)
    {
        var data = _data.Value;
        var step = NextStep(request);

        var text = request.Operation switch
        {
            LlmOperation.LinaConversation => Cycle(data.LinaQuestions, step),
            LlmOperation.HintGeneration => Cycle(data.Hints, step),
            LlmOperation.ConceptEvaluation => step < data.EvaluationSteps.Count
                ? data.EvaluationSteps[step].GetRawText()
                : "{\"evaluations\":[]}",
            LlmOperation.FinalReview => data.FinalReview.ValueKind == JsonValueKind.Undefined
                ? "{\"evaluations\":[]}"
                : data.FinalReview.GetRawText(),
            _ => throw new LlmUnavailableException(
                "Topic extraction is not available in demo mode. Use POST /api/demo/session instead.")
        };

        return Task.FromResult(new LlmResponse(text, "Demo", "sample-replay", null, null, TimeSpan.Zero, IsSampleData: true));
    }

    private int NextStep(LlmRequest request) =>
        _counters.AddOrUpdate((request.SessionId ?? Guid.Empty, request.Operation), 0, (_, v) => v + 1);

    private static string Cycle(List<string> items, int step) =>
        items.Count == 0
            ? throw new LlmUnavailableException("No sample responses are available.")
            : items[step % items.Count];
}