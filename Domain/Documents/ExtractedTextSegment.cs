namespace TeachBack.Domain.Documents;

/// <summary>A stable piece of extracted text. Id format: "p{page}-s{index}". Offsets are relative to the page's extracted text.</summary>
public sealed record ExtractedTextSegment(string Id, int PageNumber, string Text, int StartOffset, int EndOffset);