namespace TeachBack.Abstractions.Pdf;

public enum PdfFailure { Corrupted, PasswordProtected, TooManyPages }

public sealed class PdfExtractionException(PdfFailure failure, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public PdfFailure Failure { get; } = failure;
}

public sealed record PdfExtractionResult(IReadOnlyList<DocumentPage> Pages);

public interface IPdfTextExtractor
{
    /// <exception cref="PdfExtractionException">Corrupted, password-protected, or too many pages.</exception>
    Task<PdfExtractionResult> ExtractAsync(byte[] content, int maxPages, CancellationToken cancellationToken);
}