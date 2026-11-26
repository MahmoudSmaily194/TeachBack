namespace TeachBack.BackgroundServices;

public sealed class ExpiryCleanupService(
    IDocumentStore documents,
    ISessionStore sessions,
    IClock clock,
    IOptions<LimitsOptions> limits,
    ILogger<ExpiryCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(limits.Value.CleanupIntervalSeconds));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try { await CleanupAsync(stoppingToken); }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Expiry cleanup failed");
                }
            }
        }
        catch (OperationCanceledException) { /* shutting down */ }
    }

    private async Task CleanupAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var removedSessions = 0;
        var removedDocuments = 0;

        foreach (var session in await sessions.GetExpiredAsync(now, ct))
        {
            if (await sessions.RemoveAsync(session.Id, ct)) removedSessions++;
        }

        foreach (var document in await documents.GetExpiredAsync(now, ct))
        {
            removedSessions += await sessions.RemoveByDocumentAsync(document.Id, ct);
            if (await documents.RemoveAsync(document.Id, ct)) removedDocuments++;
        }

        if (removedSessions > 0 || removedDocuments > 0)
        {
            logger.LogInformation("Expired data removed: {Sessions} sessions, {Documents} documents",
                removedSessions, removedDocuments);
        }
    }
}