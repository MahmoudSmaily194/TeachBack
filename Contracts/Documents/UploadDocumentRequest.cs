namespace TeachBack.Contracts.Documents;

public sealed class UploadDocumentRequest
{
    /// <summary>Multipart form field named "file".</summary>
    public IFormFile? File { get; set; }
}
