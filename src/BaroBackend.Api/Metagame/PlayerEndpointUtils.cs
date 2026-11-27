using BaroBackend.Api.Idempotency;
using BaroBackend.Domain.Metagame;
using BaroBackend.Infrastructure.Persistence;
using BaroBackend.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;

namespace BaroBackend.Api.Metagame;

public static class PlayerEndpointUtils
{
    public const int DefaultLockTimeoutMs = 2000;

    public static async Task<UpdateOperationFetchContext<Player>> FetchPlayerForUpdate<TDto>(
    Guid playerId,
    BaroDbContext db,
    IdempotencyContext<TDto> context,
    int lockTimeoutMs,
    bool usePessimisticConcurrency,
    CancellationToken ct)
    {
        // First Idempotency check
        var prevResult = await context.FindPreviousOperation(ct);
        if (prevResult is not null)
        {
#pragma warning disable CS8619 // Nullability of reference types in value doesn't match target type.
            return new(null, prevResult, null);
#pragma warning restore CS8619
        }

        var transaction = usePessimisticConcurrency ?
            await db.Database.BeginTransactionAsync(ct) :
            null;
        var player = usePessimisticConcurrency ?
            await LockPlayer(db, playerId, lockTimeoutMs, ct) :
            await db.Players.FindAsync([playerId], ct);
        if (player is null)
        {
            throw new ApiException(ApiErrorCode.PlayerNotFound, $"Player {playerId} doesn't exist");
        }

        // Second Idempotency check (race condition with lock)
        prevResult = await context.FindPreviousOperation(ct);
        return new(player, prevResult, transaction);
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "EF1002:Risk of vulnerability to SQL injection.",
        Justification = nameof(lockTimeOutMs) + " is validated; no risk of injection")]
    public static async Task<Player> LockPlayer(
        BaroDbContext db,
        Guid playerId,
        int lockTimeOutMs,
        CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "An active transaction is required.");
        }

        lockTimeOutMs = Math.Max(lockTimeOutMs, 0);

        await db.Database.ExecuteSqlRawAsync(
            $"SET LOCAL lock_timeout = '{lockTimeOutMs}ms'",
            ct);

        return await db.Players
            .FromSql(
                $"""
             SELECT *
             FROM players
             WHERE id = {playerId}
             FOR UPDATE
             """)
            .Include(p => p.Balances)
            .Include(p => p.Heroes)
            .AsTracking()
            .SingleAsync(ct);
    }
}