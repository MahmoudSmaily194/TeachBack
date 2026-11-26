namespace TeachBack.Configuration;

public sealed class AnthropicOptions
{
    public const string SectionName = "Anthropic";

    /// <summary>Supplied via User Secrets / environment variable. Never in appsettings.json.</summary>
    public string ApiKey { get; set; } = "";
    [Required, Url] public string BaseUrl { get; set; } = "https://api.anthropic.com/";
    [Required] public string ApiVersion { get; set; } = "2023-06-01";
    [Required] public string TopicExtractionModel { get; set; } = "";
    [Required] public string LinaModel { get; set; } = "";
    [Required] public string HintModel { get; set; } = "";
    [Required] public string EvaluationModel { get; set; } = "";
    [Required] public string ReportModel { get; set; } = "";
}