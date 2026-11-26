using TeachBack.Services.Documents;
using TeachBack.Services.Sessions;

namespace TeachBack.Services.Demo;

public sealed record DemoSessionResult(Document Document, Session Session);

public interface IDemoSessionService
{
    Task<DemoSessionResult> CreateAsync(SessionMode mode, CancellationToken ct);
}

public sealed class DemoSessionService(
    IDemoDataProvider demo,
    IDocumentProcessingService documents,
    ISessionService sessions) : IDemoSessionService
{
    public async Task<DemoSessionResult> CreateAsync(SessionMode mode, CancellationToken ct)
    {
        var lecture = demo.GetLecture();
        var size = lecture.Pages.Sum(p => p.Text.Length);
        var document = await documents.RegisterAsync(lecture.Title, size, lecture.Pages, isSampleData: true, ct);
        document.Topics = demo.BuildTopics(document.Id, document.Segments);

        var session = await sessions.CreateAsync(document.Id, document.Topics[0].Id, mode, ct);
        return new DemoSessionResult(document, session);
    }
}