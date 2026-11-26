using System.Text;
using System.Text.Json;

namespace TeachBack.Infrastructure.Llm.Anthropic;

/// <summary>Translates between provider-independent models and the Anthropic Messages API wire format.</summary>
internal static class AnthropicResponseMapper
{
    public static string ResolveModel(AnthropicOptions options, LlmOperation operation) => operation switch
    {
        LlmOperation.TopicExtraction => options.TopicExtractionModel,
        LlmOperation.LinaConversation => options.LinaModel,
        LlmOperation.HintGeneration => options.HintModel,
        LlmOperation.ConceptEvaluation => options.EvaluationModel,
        LlmOperation.FinalReview => options.ReportModel,
        _ => throw new ArgumentOutOfRangeException(nameof(operation))
    };

    public static object BuildBody(string model, LlmRequest request) => new
    {
        model,
        max_tokens = request.MaxOutputTokens,
        system = request.SystemPrompt,
        messages = request.Messages
            .Select(m => new { role = m.Role == LlmRole.User ? "user" : "assistant", content = m.Content })
            .ToArray()
    };

    public static LlmResponse Parse(string json, string model, TimeSpan duration)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var text = new StringBuilder();

            if (root.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
            {
                foreach (var block in content.EnumerateArray())
                {
                    if (block.TryGetProperty("type", out var type) && type.GetString() == "text"
                        && block.TryGetProperty("text", out var t))
                    {
                        text.Append(t.GetString());
                    }
                }
            }

            int? inputTokens = null, outputTokens = null;
            if (root.TryGetProperty("usage", out var usage))
            {
                if (usage.TryGetProperty("input_tokens", out var i) && i.TryGetInt32(out var iv)) inputTokens = iv;
                if (usage.TryGetProperty("output_tokens", out var o) && o.TryGetInt32(out var ov)) outputTokens = ov;
            }

            if (text.Length == 0) throw new LlmUnavailableException("The AI provider returned no text.");
            return new LlmResponse(text.ToString(), "Anthropic", model, inputTokens, outputTokens, duration);
        }
        catch (JsonException ex)
        {
            throw new LlmUnavailableException("The AI provider returned an unreadable response.", ex);
        }
    }
}