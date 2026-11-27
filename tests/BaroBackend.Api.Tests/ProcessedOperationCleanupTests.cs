using BaroBackend.Domain.Metagame;
using BaroBackend.Infrastructure;
using BaroBackend.Infrastructure.Configuration;
using BaroBackend.Infrastructure.Persistence;

using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BaroBackend.Api.Tests;

[Collection("api")]
public sealed class ProcessedOperationCleanupTests(ApiFactory factory)
{
    private static readonly TimeSpan Retention = TimeSpan.FromHours(24);

    [Fact]
    public async Task CleanupOnce_DeletesOnlyOperationsOlderThanRetention()
    {
        // The fake clock starts at the real "now", so rows created by other tests
        // (stamped with real time) are never older than the cutoff.
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var now = time.GetUtcNow();

        var player = Player.Create(TestUtils.UniquePlayerName(), now);
        var oldOperation = NewOperation(now, player.Id);
        var recentOperation = NewOperation(now, player.Id);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BaroDbContext>();
            db.Players.Add(player);
            db.ProcessedOperations.AddRange(oldOperation, recentOperation);

            // Override the creation time through the change tracker (works with private setters).
            db.Entry(oldOperation).Property(o => o.CreatedAt).CurrentValue =
                now - Retention - TimeSpan.FromHours(1);
            db.Entry(recentOperation).Property(o => o.CreatedAt).CurrentValue =
                now - Retention + TimeSpan.FromHours(1);

            await db.SaveChangesAsync();
        }

        var service = new ProcessedOperationCleanupService(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new IdempotencyOptions.Data
            {
                Retention = Retention,
                CleanupInterval = TimeSpan.FromHours(1)
            }),
            time,
            NullLogger<ProcessedOperationCleanupService>.Instance);

        var deleted = await service.CleanupOnceAsync(CancellationToken.None);

        List<Guid> remaining;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BaroDbContext>();
            var ids = new[] { oldOperation.Id, recentOperation.Id };
            remaining = await db.ProcessedOperations
                .AsNoTracking()
                .Where(o => ids.Contains(o.Id))
                .Select(o => o.Id)
                .ToListAsync();
        }

        Assert.Equal(1, deleted);
        Assert.DoesNotContain(oldOperation.Id, remaining);
        Assert.Contains(recentOperation.Id, remaining);
    }

    private static ProcessedOperation NewOperation(DateTimeOffset now, Guid playerId)
    {
        return ProcessedOperation.Create(
            now,
            Guid.NewGuid(),
            playerId,
            StatusCodes.Status200OK,
            ProcessedOperation.CalculateRequestHash("cleanup-test", null, null),
            null,
            $"/players/{playerId}");
    }
}