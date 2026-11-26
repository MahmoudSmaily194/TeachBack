namespace TeachBack.Services.Documents;

/// <summary>Splits page text into stable segments. A blank line always ends a segment; lines are packed up to maxCharacters.</summary>
public static class TextSegmenter
{
    public static IReadOnlyList<ExtractedTextSegment> Segment(int pageNumber, string text, int maxCharacters)
    {
        var segments = new List<ExtractedTextSegment>();
        int start = -1, end = -1, position = 0;

        void Add(int s, int e) =>
            segments.Add(new ExtractedTextSegment($"p{pageNumber}-s{segments.Count + 1}", pageNumber, text[s..e], s, e));

        void Flush()
        {
            if (start < 0) return;
            Add(start, end);
            start = -1;
            end = -1;
        }

        while (position < text.Length)
        {
            var newline = text.IndexOf('\n', position);
            var lineEnd = newline < 0 ? text.Length : newline;
            var next = newline < 0 ? text.Length : newline + 1;

            var s = position;
            var e = lineEnd;
            while (s < e && char.IsWhiteSpace(text[s])) s++;
            while (e > s && char.IsWhiteSpace(text[e - 1])) e--;

            if (s == e)
            {
                Flush();
            }
            else
            {
                if (e - s > maxCharacters)
                {
                    Flush();
                    while (e - s > maxCharacters)
                    {
                        Add(s, s + maxCharacters);
                        s += maxCharacters;
                    }
                }

                if (s < e)
                {
                    if (start >= 0 && e - start > maxCharacters) Flush();
                    if (start < 0) start = s;
                    end = e;
                }
            }
            position = next;
        }

        Flush();
        return segments;
    }
}