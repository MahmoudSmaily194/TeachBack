namespace TeachBack.Services.Evaluation;

/// <summary>Accepts a quotation only if it is a real excerpt of the student's text and shorter than 15 words.</summary>
public static class QuoteValidator
{
    public static string? Normalize(string? quote, IEnumerable<string> studentTexts)
    {
        if (string.IsNullOrWhiteSpace(quote)) return null;
        var q = quote.Trim().Trim('"', '“', '”', '\'').Trim();
        if (q.Length == 0) return null;
        if (q.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length >= 15) return null;
        return studentTexts.Any(t => t.Contains(q, StringComparison.OrdinalIgnoreCase)) ? q : null;
    }
}