namespace TeachBack.Configuration;

public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    [Range(1, 100000)] public int GeneralPerMinute { get; set; } = 120;
    [Range(1, 1000)] public int UploadPerMinute { get; set; } = 5;
    [Range(1, 10000)] public int AiPerMinute { get; set; } = 20;
}