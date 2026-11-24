using System.Net;

using BaroBackend.Api;
using BaroBackend.Api.Metagame.EndpointDtos;
using BaroBackend.Domain.Metagame;
using BaroBackend.Infrastructure.Persistence;
using BaroBackend.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;

using Npgsql;

public static class EndpointHelpers
{
    public static async Task<(IResult Result, bool DbStateInvalid)> SaveDbOk<TRequestDto, TResponseDto>(
        BaroDbContext db,
        RequestDto<TRequestDto> request,
        Guid playerId,
        TResponseDto? response,
        string operationName,
        CancellationToken ct)
    {
        var newOp = ProcessedOperation.Create(
            request.IdempotencyKey,
            playerId,
            ProcessedOperation.CalculateRequestHash(operationName, request.Data),
            response);
        db.ProcessedOperations.Add(newOp);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is
            PostgresException
        {
            ConstraintName: ProcessedOperationConfiguration.PkConstraintName,
            SqlState: PostgresErrorCodes.UniqueViolation
        })
        {
            var oldOp = await db.ProcessedOperations
                .AsNoTracking()
                .FirstOrDefaultAsync(op =>
                    op.Id == newOp.Id &&
                    op.PlayerId == newOp.PlayerId,
                    ct);
            if (oldOp is null)
            {
                throw;
            }

            if (oldOp.RequestHash != newOp.RequestHash)
            {
                throw new ApiException(
                    ApiErrorCode.IdempotencyError,
                    $"Idempotency check failed: {operationName}",
                    HttpStatusCode.Conflict);
            }

            return (Results.Ok(
                oldOp.DeserializeBody<TResponseDto>()),
                DbStateInvalid: true);
        }

        return (Results.Ok(response), DbStateInvalid: false);
    }

    public static async Task<(IResult Result, bool DbStateInvalid)> SaveDbCreatedAtRoute<TRequestDto, TResponseDto>(
        BaroDbContext db,
        LinkGenerator linkGenerator,
        HttpContext httpContext,
        RequestDto<TRequestDto> request,
        Guid playerId,
        TResponseDto? response,
        string operationName,
        string responseLocationName,
        object responseLocationData,
        CancellationToken ct)
    {
        var responseLocation = linkGenerator.GetPathByName(
            httpContext,
            responseLocationName,
            responseLocationData);

        var newOp = ProcessedOperation.Create(
            request.IdempotencyKey,
            playerId,
            ProcessedOperation.CalculateRequestHash(operationName, request.Data),
            response,
            responseLocation);
        db.ProcessedOperations.Add(newOp);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is
            PostgresException
        {
            ConstraintName: ProcessedOperationConfiguration.PkConstraintName,
            SqlState: PostgresErrorCodes.UniqueViolation
        })
        {
            var oldOp = await db.ProcessedOperations
                .AsNoTracking()
                .FirstOrDefaultAsync(op =>
                    op.Id == newOp.Id &&
                    op.PlayerId == newOp.PlayerId,
                    ct);
            if (oldOp is null)
            {
                throw;
            }

            if (oldOp.RequestHash != newOp.RequestHash)
            {
                throw new ApiException(
                    ApiErrorCode.IdempotencyError,
                    $"Idempotency check failed: {operationName}",
                    HttpStatusCode.Conflict);
            }

            return (Results.Created(
                oldOp.ResponseLocation,
                oldOp.DeserializeBody<TResponseDto>()),
                DbStateInvalid: true);
        }

        return (Results.Created(responseLocation, response),
            DbStateInvalid: false);
    }
}