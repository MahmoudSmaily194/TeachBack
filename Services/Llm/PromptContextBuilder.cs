using System.Text;

namespace TeachBack.Services.Llm;

/// <summary>Renders untrusted lecture/student text into prompt sections. Angle brackets are escaped so the text cannot forge tags.</summary>
public static class PromptContextBuilder
{
    public static string Escape(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    public static string RenderSegments(IEnumerable<ExtractedTextSegment> segments, int maxCharacters)
    {
        var sb = new StringBuilder();
        foreach (var s in segments)
        {
            var block = $"[{s.Id} | page {s.PageNumber}]\n{Escape(s.Text)}\n\n";
            if (sb.Length + block.Length > maxCharacters) break;
            sb.Append(block);
        }
        return sb.ToString();
    }

    public static string RenderProgress(IEnumerable<Concept> concepts) =>
        string.Join("\n", concepts.Select(c => $"{c.Position + 1}. [{c.Status}] {Escape(c.Title)} (id {c.Id})"));

    public static string RenderHistory(IEnumerable<Message> messages) =>
        string.Join("\n", messages.Select(m => $"{(m.Role == MessageRole.Student ? "Student" : "Lina")}: {Escape(m.Text)}"));
}