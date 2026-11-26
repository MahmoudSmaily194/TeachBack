using System.Text.RegularExpressions;

namespace TeachBack.Services.Lina;

public static partial class LinaTextFormatter
{
    [GeneratedRegex(@"(?<=[\.\!\?؟。…])\s+")]
    private static partial Regex SentenceBoundary();

    /// <summary>Trims and caps Lina's reply at three sentences.</summary>
    public static string Format(string raw, int maxSentences = 3)
    {
        var text = raw.Trim().Trim('"', '“', '”').Trim();
        var sentences = SentenceBoundary().Split(text).Where(s => !string.IsNullOrWhiteSpace(s)).Take(maxSentences);
        return string.Join(" ", sentences);
    }
}