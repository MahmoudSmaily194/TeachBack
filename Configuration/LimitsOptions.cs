namespace TeachBack.Configuration;

public sealed class LimitsOptions
{
    public const string SectionName = "Limits";

    [Range(1024, 200_000_000)] public long MaxUploadBytes { get; set; } = 25 * 1024 * 1024;
    [Range(1024, 50_000_000)] public long MaxRequestBodyBytes { get; set; } = 1024 * 1024;
    [Range(1, 20000)] public int MaxStudentMessageCharacters { get; set; } = 2000;
    [Range(2, 10000)] public int MaxMessagesPerSession { get; set; } = 100;
    [Range(1, 10080)] public int SessionInactivityMinutes { get; set; } = 60;
    [Range(1, 10080)] public int DocumentLifetimeMinutes { get; set; } = 60;
    [Range(5, 3600)] public int CleanupIntervalSeconds { get; set; } = 60;
    [Range(1, 50)] public int RecentMessageCount { get; set; } = 10;
}