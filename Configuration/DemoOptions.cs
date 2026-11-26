namespace TeachBack.Configuration;

public sealed class DemoOptions
{
    public const string SectionName = "Demo";

    /// <summary>When true, ALL LLM calls are replayed from sample data (no internet / API key needed).</summary>
    public bool Enabled { get; set; }
    [Required] public string SampleDataPath { get; set; } = "Demo/SampleData";
}