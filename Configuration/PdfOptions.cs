namespace TeachBack.Configuration;

public sealed class PdfOptions
{
    public const string SectionName = "Pdf";

    [Range(1, 5000)] public int MaxPages { get; set; } = 200;
    [Range(1000, 5_000_000)] public int MaxExtractedCharacters { get; set; } = 250_000;
    [Range(100, 5000)] public int MaxSegmentCharacters { get; set; } = 600;
    [Range(0, 100000)] public int MinReadableCharacters { get; set; } = 100;
}