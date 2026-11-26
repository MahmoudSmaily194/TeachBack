namespace TeachBack.Common;

/// <summary>Factory for every AppException so messages and status codes live in one place.</summary>
public static class AppErrors
{
    public static AppException InvalidFile() => new(ErrorCodes.InvalidFile, "Only PDF files are supported.", 400);
    public static AppException InvalidPdf() => new(ErrorCodes.InvalidPdf, "The uploaded file is not a valid PDF.", 400);
    public static AppException EmptyFile() => new(ErrorCodes.EmptyFile, "The uploaded file is empty.", 400);
    public static AppException FileTooLarge(long maxBytes) =>
        new(ErrorCodes.FileTooLarge, $"The file exceeds the maximum size of {maxBytes / (1024 * 1024)} MB.", 413);
    public static AppException DocumentTooLarge(string detail) => new(ErrorCodes.DocumentTooLarge, detail, 422);
    public static AppException UnreadablePdf() =>
        new(ErrorCodes.UnreadablePdf, "The PDF could not be read. It may be corrupted.", 422);
    public static AppException PasswordProtectedPdf() =>
        new(ErrorCodes.PasswordProtectedPdf, "Password-protected PDFs are not supported. Please upload an unprotected copy.", 422);
    public static AppException NoReadableText() =>
        new(ErrorCodes.NoReadableText, "No readable text was found. The PDF may be scanned images, and OCR is not supported yet.", 422);
    public static AppException DocumentNotFound() =>
        new(ErrorCodes.DocumentNotFound, "The document was not found or has expired.", 404);
    public static AppException SessionNotFound() => new(ErrorCodes.SessionNotFound, "The session was not found.", 404);
    public static AppException SessionExpired() =>
        new(ErrorCodes.SessionExpired, "The session expired due to inactivity.", 410);
    public static AppException InvalidTopic(string message) => new(ErrorCodes.InvalidTopic, message, 400);
    public static AppException SessionPaused() =>
        new(ErrorCodes.SessionPaused, "The session is paused. Resume it to continue.", 409);
    public static AppException SessionEnded() =>
        new(ErrorCodes.SessionEnded, "The session has ended and is read-only.", 409);
    public static AppException InvalidSessionState(string message) => new(ErrorCodes.InvalidSessionState, message, 409);
    public static AppException MessageTooLong(int max) =>
        new(ErrorCodes.MessageTooLong, $"Messages are limited to {max} characters.", 400);
    public static AppException MessageLimitReached() =>
        new(ErrorCodes.MessageLimitReached, "This session reached its maximum number of messages. Please end it.", 409);
    public static AppException NoNextConcept() =>
        new(ErrorCodes.NoNextConcept, "This is already the last concept.", 409);
    public static AppException Validation(string message) => new(ErrorCodes.ValidationError, message, 400);
    public static AppException RateLimited() =>
        new(ErrorCodes.RateLimited, "Too many requests. Please slow down and try again shortly.", 429);
    public static AppException AiTimeout() =>
        new(ErrorCodes.AiTimeout, "The AI service took too long to respond. Please try again.", 504);
    public static AppException AiUnavailable() =>
        new(ErrorCodes.AiUnavailable, "The AI service is currently unavailable. Please try again later.", 503);
    public static AppException AiNotConfigured() =>
        new(ErrorCodes.AiNotConfigured, "The AI service is not configured on the server.", 503);
    public static AppException AiRateLimited() =>
        new(ErrorCodes.AiRateLimited, "The AI service is busy. Please try again in a moment.", 503);
    public static AppException AiMalformedResponse() =>
        new(ErrorCodes.AiMalformedResponse, "The AI service returned an unusable response. Please try again.", 502);
    public static AppException AiCallLimitReached() =>
        new(ErrorCodes.AiCallLimitReached, "This session reached its AI usage limit.", 429);
    public static AppException Internal() =>
        new(ErrorCodes.InternalError, "An unexpected error occurred.", 500);
}