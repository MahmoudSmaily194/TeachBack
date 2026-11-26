namespace TeachBack.Abstractions.Llm;

public class LlmException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Temporary failure: eligible for one infrastructure retry.</summary>
public class LlmTransientException(string message, Exception? inner = null) : LlmException(message, inner);

public sealed class LlmTimeoutException(string message) : LlmTransientException(message);

public sealed class LlmRateLimitedException(string message) : LlmTransientException(message);

public sealed class LlmConfigurationException(string message) : LlmException(message);

public sealed class LlmUnavailableException(string message, Exception? inner = null) : LlmException(message, inner);