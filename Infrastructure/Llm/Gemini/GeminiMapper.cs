using System.Text;
using System.Text.Json;

namespace TeachBack.Infrastructure.Llm.Gemini;

/// <summary>Translates between provider-independent models and the Gemini generateContent wire format.</summary>
internal static class GeminiMapper
{
    public static string ResolveModel(GeminiOptions options, LlmOperation operation) => operation switch
    {
        LlmOperation.TopicExtraction => options.TopicExtractionModel,
        LlmOperation.LinaConversation => options.LinaModel,
        LlmOperation.HintGeneration => options.HintModel,
        LlmOperation.ConceptEvaluation => options.EvaluationModel,
        LlmOperation.FinalReview => options.ReportModel,
        _ => throw new ArgumentOutOfRangeException(nameof(operation))
    };

    private static bool WantsJson(LlmOperation operation) =>
        operation is LlmOperation.TopicExtraction or LlmOperation.ConceptEvaluation or LlmOperation.FinalReview;

    public static object BuildBody(GeminiOptions options, LlmRequest request)
    {
        var generationConfig = new Dictionary<string, object>
        {
            ["maxOutputTokens"] = request.MaxOutputTokens,
            ["temperature"] = WantsJson(request.Operation) ? 0.2 : 0.7
        };
        if (WantsJson(request.Operation)) generationConfig["responseMimeType"] = "application/json";
        if (options.ThinkingBudget is { } budget)
            generationConfig["thinkingConfig"] = new { thinkingBudget = budget };

        return new
        {
            systemInstruction = new { parts = new[] { new { text = request.SystemPrompt } } },
            contents = request.Messages.Select(m => new
            {
                role = m.Role == LlmRole.User ? "user" : "model",
                parts = new[] { new { text = m.Content } }
            }).ToArray(),
            generationConfig
        };
    }

    public static LlmResponse Parse(string json, string model, TimeSpan duration)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var text = new StringBuilder();

            if (root.TryGetProperty("candidates", out var candidates) && candidates.ValueKind == JsonValueKind.Array
                && candidates.GetArrayLength() > 0)
            {
                var first = candidates[0];
                if (first.TryGetProperty("content", out var content) &&
                    content.TryGetProperty("parts", out var parts) && parts.ValueKind == JsonValueKind.Array)
                {
                    foreach (var part in parts.EnumerateArray())
                    {
                        if (part.TryGetProperty("text", out var t)) text.Append(t.GetString());
                    }
                }
            }

            int? inputTokens = null, outputTokens = null;
            if (root.TryGetProperty("usageMetadata", out var usage))
            {
                if (usage.TryGetProperty("promptTokenCount", out var i) && i.TryGetInt32(out var iv)) inputTokens = iv;
                if (usage.TryGetProperty("candidatesTokenCount", out var o) && o.TryGetInt32(out var ov)) outputTokens = ov;
            }

            // Empty text usually means the answer was blocked by a safety filter or cut off.
            if (text.Length == 0) throw new LlmUnavailableException("The AI provider returned no text.");
            return new LlmResponse(text.ToString(), "Gemini", model, inputTokens, outputTokens, duration);
        }
        catch (JsonException ex)
        {
            throw new LlmUnavailableException("The AI provider returned an unreadable response.", ex);
        }
    }
}