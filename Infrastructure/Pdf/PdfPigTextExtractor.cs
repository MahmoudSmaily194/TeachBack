using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using UglyToad.PdfPig.Exceptions;

namespace TeachBack.Infrastructure.Pdf;

public sealed class PdfPigTextExtractor : IPdfTextExtractor
{
    public Task<PdfExtractionResult> ExtractAsync(byte[] content, int maxPages, CancellationToken cancellationToken) =>
        Task.Run(() => Extract(content, maxPages, cancellationToken), cancellationToken);

    private static PdfExtractionResult Extract(byte[] content, int maxPages, CancellationToken ct)
    {
        try
        {
            using var pdf = PdfDocument.Open(content);
            if (pdf.NumberOfPages > maxPages)
            {
                throw new PdfExtractionException(PdfFailure.TooManyPages,
                    $"The document has {pdf.NumberOfPages} pages. The maximum is {maxPages}.");
            }

            var pages = new List<DocumentPage>();
            foreach (var page in pdf.GetPages())
            {
                ct.ThrowIfCancellationRequested();
                var text = (ContentOrderTextExtractor.GetText(page) ?? string.Empty)
                    .Replace("\r\n", "\n").Replace('\r', '\n').Replace("\0", string.Empty).Trim();
                pages.Add(new DocumentPage(page.Number, text));
            }
            return new PdfExtractionResult(pages);
        }
        catch (PdfExtractionException) { throw; }
        catch (OperationCanceledException) { throw; }
        catch (PdfDocumentEncryptedException ex)
        {
            throw new PdfExtractionException(PdfFailure.PasswordProtected, "The PDF is password-protected.", ex);
        }
        catch (Exception ex)
        {
            throw new PdfExtractionException(PdfFailure.Corrupted, "The PDF could not be parsed.", ex);
        }
    }
}