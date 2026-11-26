namespace TeachBack.Common;

/// <summary>Stable, frontend-facing error codes.</summary>
public static class ErrorCodes
{
    public const string InvalidFile = "INVALID_FILE";
    public const string InvalidPdf = "INVALID_PDF";
    public const string EmptyFile = "EMPTY_FILE";
    public const string FileTooLarge = "FILE_TOO_LARGE";
    public const string DocumentTooLarge = "DOCUMENT_TOO_LARGE";
    public const string UnreadablePdf = "UNREADABLE_PDF";
    public const string PasswordProtectedPdf = "PASSWORD_PROTECTED_PDF";
    public const string NoReadableText = "NO_READABLE_TEXT";
    public const string DocumentNotFound = "DOCUMENT_NOT_FOUND";
    public const string SessionNotFound = "SESSION_NOT_FOUND";
    public const string SessionExpired = "SESSION_EXPIRED";
    public const string InvalidTopic = "INVALID_TOPIC";
    public const string SessionPaused = "SESSION_PAUSED";
    public const string SessionEnded = "SESSION_ENDED";
    public const string InvalidSessionState = "INVALID_SESSION_STATE";
    public const string MessageTooLong = "MESSAGE_TOO_LONG";
    public const string MessageLimitReached = "MESSAGE_LIMIT_REACHED";
    public const string NoNextConcept = "NO_NEXT_CONCEPT";
    public const string ValidationError = "VALIDATION_ERROR";
    public const string RateLimited = "RATE_LIMITED";
    public const string AiTimeout = "AI_TIMEOUT";
    public const string AiUnavailable = "AI_UNAVAILABLE";
    public const string AiNotConfigured = "AI_NOT_CONFIGURED";
    public const string AiRateLimited = "AI_RATE_LIMITED";
    public const string AiMalformedResponse = "AI_MALFORMED_RESPONSE";
    public const string AiCallLimitReached = "AI_CALL_LIMIT_REACHED";
    public const string InternalError = "INTERNAL_ERROR";
}