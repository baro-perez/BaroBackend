using Microsoft.EntityFrameworkCore.Storage;

namespace BaroBackend.Api.Idempotency;

public sealed class UpdateOperationFetchContext<TEntity>(
    TEntity? entity,
    IResult? previousResult,
    IDbContextTransaction? transaction) : IAsyncDisposable
{
    public TEntity Entity { get; } = entity!;
    public IResult? PreviousResult { get; } = previousResult;
    public IDbContextTransaction? Transaction { get; } = transaction;

    public ValueTask DisposeAsync()
    {
        return Transaction?.DisposeAsync() ?? ValueTask.CompletedTask;
    }
}