using TeachBack.Services.Documents;

namespace TeachBack.Services.Documents;

public sealed class DocumentProcessingService(
    IPdfTextExtractor extractor,
    IDocumentStore documents,
    ISessionStore sessions,
    IClock clock,
    IOptions<LimitsOptions> limits,
    IOptions<PdfOptions> pdfOptions,
    ILogger<DocumentProcessingService> logger) : IDocumentProcessingService
{
    public async Task<Document> ProcessUploadAsync(string fileName, long declaredLength, Stream content, CancellationToken ct)
    {
        var maxBytes = limits.Value.MaxUploadBytes;
        var pdf = pdfOptions.Value;

        if (string.IsNullOrWhiteSpace(fileName) ||
            !string.Equals(Path.GetExtension(fileName), ".pdf", StringComparison.OrdinalIgnoreCase))
            throw AppErrors.InvalidFile();
        if (declaredLength <= 0) throw AppErrors.EmptyFile();
        if (declaredLength > maxBytes) throw AppErrors.FileTooLarge(maxBytes);

        var bytes = await ReadBoundedAsync(content, maxBytes, ct);
        if (bytes.Length == 0) throw AppErrors.EmptyFile();
        if (!HasPdfSignature(bytes)) throw AppErrors.InvalidPdf();

        PdfExtractionResult extraction;
        try
        {
            extraction = await extractor.ExtractAsync(bytes, pdf.MaxPages, ct);
        }
        catch (PdfExtractionException ex)
        {
            throw ex.Failure switch
            {
                PdfFailure.PasswordProtected => AppErrors.PasswordProtectedPdf(),
                PdfFailure.TooManyPages => AppErrors.DocumentTooLarge(ex.Message),
                _ => AppErrors.UnreadablePdf()
            };
        }

        var totalCharacters = extraction.Pages.Sum(p => p.Text.Length);
        if (totalCharacters > pdf.MaxExtractedCharacters)
            throw AppErrors.DocumentTooLarge($"The document contains too much text (limit: {pdf.MaxExtractedCharacters} characters).");

        var readable = extraction.Pages.Sum(p => p.Text.Count(c => !char.IsWhiteSpace(c)));
        if (readable < pdf.MinReadableCharacters) throw AppErrors.NoReadableText();

        var document = await RegisterAsync(SanitizeFileName(fileName), bytes.Length, extraction.Pages, false, ct);
        logger.LogInformation("Document {DocumentId} processed: {Pages} pages, {Characters} characters, {Segments} segments",
            document.Id, document.PageCount, document.TotalCharacters, document.Segments.Count);
        return document;
    }

    public async Task<Document> RegisterAsync(string fileName, long sizeBytes, IReadOnlyList<DocumentPage> pages, bool isSampleData, CancellationToken ct)
    {
        var segments = pages.SelectMany(p => TextSegmenter.Segment(p.PageNumber, p.Text, pdfOptions.Value.MaxSegmentCharacters)).ToList();
        var now = clock.UtcNow;
        var document = new Document(Guid.NewGuid(), fileName, sizeBytes, pages.Count, pages.Sum(p => p.Text.Length),
            now, now.AddMinutes(limits.Value.DocumentLifetimeMinutes), pages, segments, isSampleData);
        await documents.AddAsync(document, ct);
        return document;
    }

    public async Task<Document> GetAsync(Guid documentId, CancellationToken ct)
    {
        var document = await documents.GetAsync(documentId, ct) ?? throw AppErrors.DocumentNotFound();
        if (document.ExpiresAt <= clock.UtcNow)
        {
            await sessions.RemoveByDocumentAsync(documentId, ct);
            await documents.RemoveAsync(documentId, ct);
            throw AppErrors.DocumentNotFound();
        }
        return document;
    }

    public async Task DeleteAsync(Guid documentId, CancellationToken ct)
    {
        _ = await GetAsync(documentId, ct);
        var removedSessions = await sessions.RemoveByDocumentAsync(documentId, ct);
        await documents.RemoveAsync(documentId, ct);
        logger.LogInformation("Document {DocumentId} deleted with {Sessions} sessions", documentId, removedSessions);
    }

    private static async Task<byte[]> ReadBoundedAsync(Stream stream, long maxBytes, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > maxBytes) throw AppErrors.FileTooLarge(maxBytes);
            buffer.Write(chunk, 0, read);
        }
        return buffer.ToArray();
    }

    private static bool HasPdfSignature(byte[] bytes) =>
        bytes.AsSpan(0, Math.Min(1024, bytes.Length)).IndexOf("%PDF-"u8) >= 0;

    private static string SanitizeFileName(string fileName)
    {
        var name = new string(Path.GetFileName(fileName).Where(c => !char.IsControl(c)).ToArray());
        return name.Length > 255 ? name[..255] : name;
    }
}