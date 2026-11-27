using BaroBackend.Infrastructure.Configuration;
using BaroBackend.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BaroBackend.Infrastructure;

public class ProcessedOperationCleanupService(
    IServiceScopeFactory scopeFactory,
    IOptions<IdempotencyOptions.Data> options,
    TimeProvider time,
    ILogger<ProcessedOperationCleanupService> logger) 
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.CleanupInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await CleanupOnceAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Processed operation cleanup failed; will retry next tick.");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown, ignore
        }
    }
    public async Task<int> CleanupOnceAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BaroDbContext>();

        var cutoff = time.GetUtcNow() - options.Value.Retention;
        var count = await db.ProcessedOperations
            .Where(o => o.CreatedAt < cutoff)
            .ExecuteDeleteAsync(ct);

        if (count > 0 && logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Purged {count} rows from {table}", count, nameof(db.ProcessedOperations));
        }

        return count;
    }
}