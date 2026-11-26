using System.Net;

using BaroBackend.Domain.Metagame;
using BaroBackend.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using Npgsql;

namespace BaroBackend.Api;

public static class IdempotencyHelpers
{
    public const string IdempotentReplayed = "Idempotent-Replayed";
    public const string IdempotentKey = "Idempotent-Key";

    public static ProcessedOperation CreateOperation<TRequestDto, TResponseDto>(
        IdempotencyContext<TRequestDto> context,
        int statusCode,
        TResponseDto? response,
        string? responseLocation = null)
    {
        return ProcessedOperation.Create(
            context.IdempotencyKey,
            context.PlayerId,
            statusCode,
            context.CalculateHash(),
            response,
            responseLocation);
    }

    public static async Task<IResult?> SaveDbCheckIdempotency<TRequestDto>(
        IdempotencyContext<TRequestDto> context,
        ProcessedOperation newOp,
        CancellationToken ct)
    {
        context.Db.ProcessedOperations.Add(newOp);

        try
        {
            await context.Db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is
            PostgresException
        {
            ConstraintName: ProcessedOperationConfiguration.PkConstraintName,
            SqlState: PostgresErrorCodes.UniqueViolation
        } postgresEx)
        {
            var oldOp = await GetOldOperationOnIdempotencyCheckFailed(
                context, newOp, postgresEx, ct);
            return new StoredResult(oldOp);
        }

        return null;
    }

    public static async Task<(IResult Result, bool WasIdempotentReplay)> SaveDbOk<TRequestDto, TResponseDto>(
        IdempotencyContext<TRequestDto> context,
        TResponseDto? response,
        CancellationToken ct)
    {
        var op = CreateOperation(context, StatusCodes.Status200OK, response);
        var prevResult = await SaveDbCheckIdempotency(context, op, ct);
        return (prevResult ?? Results.Ok(response), prevResult != null);
    }

    public static async Task<(IResult Result, bool WasIdempotentReplay)> SaveDbCreated<TRequestDto, TResponseDto>(
        IdempotencyContext<TRequestDto> context,
        LinkGenerator linkGenerator,
        HttpContext httpContext,
        TResponseDto? response,
        string responseLocationName,
        object responseLocationData,
        CancellationToken ct)
    {
        var responseLocation = linkGenerator.GetPathByName(
            httpContext, responseLocationName, responseLocationData);
        var op = CreateOperation(context,
            StatusCodes.Status201Created, response,
            responseLocation);
        var prevResult = await SaveDbCheckIdempotency(context, op, ct);
        return (prevResult ?? Results.Created(responseLocation, response),
            prevResult != null);
    }

    private static async Task<ProcessedOperation> GetOldOperationOnIdempotencyCheckFailed<TRequestDto>(
        IdempotencyContext<TRequestDto> context, 
        ProcessedOperation newOp,
        PostgresException postgresEx,
        CancellationToken ct)
    {
        var oldOp = await context.Db.ProcessedOperations
            .AsNoTracking()
            .FirstOrDefaultAsync(op =>
                op.Id == newOp.Id &&
                op.PlayerId == newOp.PlayerId,
                ct);
        if (oldOp is null)
        {
            throw postgresEx;
        }

        if (oldOp.RequestHash != newOp.RequestHash)
        {
            throw new ApiException(
                ApiErrorCode.IdempotencyError,
                $"Idempotency check failed: {context.OperationName}",
                HttpStatusCode.Conflict);
        }

        return oldOp;
    }

    public static async Task<IResult?> FindPreviousOperation<TRequestDto>(
        this IdempotencyContext<TRequestDto> context,
        CancellationToken ct)
    {
        var oldOp = await FindExistingOp(context, ct);
        return oldOp is null ? null : new StoredResult(oldOp);
    }

    private static async Task<ProcessedOperation?> FindExistingOp<TRequestDto>(
        IdempotencyContext<TRequestDto> context,
        CancellationToken ct)
    {
        var oldOp = await context.Db.ProcessedOperations
            .AsNoTracking()
            .FirstOrDefaultAsync(op =>
                op.Id == context.IdempotencyKey &&
                op.PlayerId == context.PlayerId,
                ct);


        if (oldOp is null)
        {
            return null;
        }

        var hash = context.CalculateHash();
        if (oldOp.RequestHash != hash)
        {
            throw new ApiException(ApiErrorCode.IdempotencyError,
                    $"Idempotency key reused for different: {context.OperationName} operation");
        }

        return oldOp;
    }

    public static string CalculateHash<TRequestDto>(this IdempotencyContext<TRequestDto> context)
    {
        return ProcessedOperation.CalculateRequestHash(
            context.OperationName,
            context.OperationParameters,
            context.Request);
    }
}

public sealed class UpdateOperationFetchContext<TEntity>(
    TEntity? player,
    IResult? previousResult,
    IDbContextTransaction? transaction) : IAsyncDisposable
{
    public TEntity Entity { get; } = player;
    public IResult? PreviousResult { get; } = previousResult;
    public IDbContextTransaction? Transaction { get; } = transaction;

    public ValueTask DisposeAsync()
    {
        return Transaction?.DisposeAsync() ?? ValueTask.CompletedTask;
    }
}