using TeachBack.Contracts.Documents;
using TeachBack.Contracts.Topics;


namespace TeachBack.Contracts.Sessions;

public sealed record DemoSessionResponse(
    DocumentResponse Document,
    IReadOnlyList<TopicResponse> Topics,
    SessionResponse Session,
    string Notice);