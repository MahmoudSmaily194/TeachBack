namespace TeachBack.Contracts;

public sealed record ErrorBody(string Code, string Message, string RequestId);

public sealed record ErrorResponse(ErrorBody Error);