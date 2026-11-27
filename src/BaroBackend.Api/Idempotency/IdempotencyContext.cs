using BaroBackend.Api.Metagame.EndpointDtos;
using BaroBackend.Infrastructure.Configuration;
using BaroBackend.Infrastructure.Persistence;

using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;

namespace BaroBackend.Api.Idempotency;

public readonly struct IdempotencyContext<TRequestDto>
{
    public readonly BaroDbContext Db;
    public readonly Guid IdempotencyKey;
    public readonly Guid PlayerId;
    public readonly TRequestDto Request;
    public readonly string OperationName;
    public readonly object[]? OperationParameters;

    public IdempotencyContext (
        BaroDbContext db,
        Guid playerId,
        Guid idempotencyKey,
        TRequestDto request,
        string operationName,
        object[]? operationParameters)
    {
        if (idempotencyKey == default)
        {
            throw new ApiException(
                ApiErrorCode.IdempotencyKeyMissing,
                "Idempotency key missing");
        }

        if (idempotencyKey == default)
        {
            throw new ApiException(
                ApiErrorCode.IdempotencyPlayerMissing,
                "Idempotency player missing");
        }

        this.Db = db;
        this.IdempotencyKey = idempotencyKey;
        this.PlayerId = playerId;
        this.Request = request;
        this.OperationName = operationName;
        this.OperationParameters = operationParameters;
    }
}

public static class IdempotencyContext
{
    public static IdempotencyContext<TRequestDto> Create<TRequestDto>(
        BaroDbContext db,
        Guid idempotencyKey,
        Guid playerId,
        TRequestDto request,
        string operationName,
        object[]? operationParameters)
    {
        return new IdempotencyContext<TRequestDto>(
            db: db, 
            idempotencyKey: idempotencyKey, 
            playerId: playerId, 
            request: request, 
            operationName: operationName,
            operationParameters: operationParameters);
    }

    public static IdempotencyContext<EmptyDto> Create(
        BaroDbContext db,
        Guid idempotencyKey,
        Guid playerId,
        string operationName,
        object[]? operationParameters)
    {
        return Create(
            db: db, 
            idempotencyKey: idempotencyKey, 
            playerId: playerId,
            request: new EmptyDto(), 
            operationName: operationName,
            operationParameters: operationParameters);
    }
}