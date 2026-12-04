using EduQuest.Application.Services;

namespace EduQuest.Api.Background;

/// <summary>
/// GDPR storage limitation: purges old challenge sessions once at startup and then every day.
/// Each run uses its own DI scope (repositories are scoped) and never crashes the host.
/// </summary>
public sealed class RetentionWorker(IServiceScopeFactory scopes, ILogger<RetentionWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Let the database initializer finish first.
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken).ConfigureAwait(false);
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var retention = scope.ServiceProvider.GetRequiredService<IDataRetentionService>();
                var deleted = await retention.PurgeAsync(stoppingToken);
                if (deleted > 0) logger.LogInformation("Retention: {Count} old challenge sessions deleted", deleted);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Retention run failed; will retry at the next interval");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
