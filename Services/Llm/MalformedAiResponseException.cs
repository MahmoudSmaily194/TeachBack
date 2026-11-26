namespace TeachBack.Services.Llm;

/// <summary>Thrown by parse/validate delegates. The reason must be technical only (no student or lecture text).</summary>
public sealed class MalformedAiResponseException(string reason) : Exception(reason);