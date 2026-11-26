using System.Collections.Concurrent;

namespace TeachBack.Services.Llm;

public static class PromptNames
{
    public const string TopicExtraction = "TopicExtraction/system-prompt.txt";
    public const string LinaSystem = "Lina/system-prompt.txt";
    public const string LinaHint = "Lina/hint-prompt.txt";
    public const string Evaluation = "Evaluation/system-prompt.txt";
    public const string FinalReview = "Reporting/system-prompt.txt";
}

/// <summary>Loads prompt text files copied to the output folder, with caching.</summary>
public sealed class PromptLibrary
{
    private readonly ConcurrentDictionary<string, string> _cache = new();

    public string Get(string name) => _cache.GetOrAdd(name, n =>
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Prompts", n);
        return File.Exists(path)
            ? File.ReadAllText(path)
            : throw new FileNotFoundException($"Prompt file missing: {n}");
    });
}