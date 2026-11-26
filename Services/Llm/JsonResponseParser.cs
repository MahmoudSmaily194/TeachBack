using System.Text.Json;
using TeachBack.Services.Llm;

namespace TeachBack.Services.Llm;

public static class JsonResponseParser
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
    };

    /// <summary>Extracts the outermost JSON object (tolerating ``` fences) and deserializes it.</summary>
    public static T Parse<T>(string text) where T : class
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start) throw new MalformedAiResponseException("No JSON object found.");

        try
        {
            return JsonSerializer.Deserialize<T>(text[start..(end + 1)], Options)
                   ?? throw new MalformedAiResponseException("Empty JSON.");
        }
        catch (JsonException)
        {
            throw new MalformedAiResponseException("JSON did not match the expected structure.");
        }
    }
}