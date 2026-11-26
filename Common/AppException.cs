namespace TeachBack.Common;

/// <summary>An expected, user-presentable failure. The global handler turns it into the JSON error format.</summary>
public sealed class AppException(string code, string message, int statusCode) : Exception(message)
{
    public string Code { get; } = code;
    public int StatusCode { get; } = statusCode;
}