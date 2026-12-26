using WichtelApp.Data;
using Microsoft.EntityFrameworkCore;

namespace WichtelApp.Services;

public sealed class ExpiredDrawCleanupService(
    IDbContextFactory<ApplicationDbContext> dbFactory,
    ILogger<ExpiredDrawCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                int removed;
                await using (var db = await dbFactory.CreateDbContextAsync(stoppingToken))
                {
                    removed = await RoundCalendar.DeleteExpiredDrawsAsync(db, cancellationToken: stoppingToken);
                }
                if (removed > 0)
                    logger.LogInformation("{Count} Zuteilungen abgelaufener Wichtelrunden entfernt.", removed);

                await Task.Delay(RoundCalendar.UntilNextDay(), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Abgelaufene Auslosungen konnten nicht bereinigt werden.");
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }
}
