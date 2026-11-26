namespace TeachBack.Contracts.Documents;

public sealed record DocumentResponse(
    Guid Id,
    string FileName,
    long SizeBytes,
    int PageCount,
    int TotalCharacters,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    bool IsSampleData);