namespace TeachBack.Services.Reporting;

public interface IReportService
{
    Task<Report> BuildFinalAsync(Session session, DateTimeOffset endedAt, CancellationToken ct);
    Report BuildProvisional(Session session);
}