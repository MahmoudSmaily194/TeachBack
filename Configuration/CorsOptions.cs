namespace TeachBack.Configuration;

public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public const string PolicyName = "Frontend";

    [Required, MinLength(1)] public string[] AllowedOrigins { get; set; } = [];
}