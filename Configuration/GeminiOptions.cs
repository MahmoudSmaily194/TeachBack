namespace TeachBack.Configuration;

public sealed class GeminiOptions
{
    public const string SectionName = "Gemini";

    /// <summary>Supplied via User Secrets / environment variable. Never in appsettings.json.</summary>
    public string ApiKey { get; set; } = "";
    [Required, Url] public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/";
    [Required] public string TopicExtractionModel { get; set; } = "";
    [Required] public string LinaModel { get; set; } = "";
    [Required] public string HintModel { get; set; } = "";
    [Required] public string EvaluationModel { get; set; } = "";
    [Required] public string ReportModel { get; set; } = "";
    /// <summary>Null = model default. 0 = thinking off (Flash models only). -1 = dynamic.</summary>
    public int? ThinkingBudget { get; set; }
}