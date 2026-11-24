using BaroBackend.Api.Metagame.EndpointDtos;
using BaroBackend.Infrastructure.Persistence;

namespace BaroBackend.Api;

public record IdempotencyContext<TRequestDto>(
    BaroDbContext Db,
    RequestDto<TRequestDto> Request,
    Guid PlayerId,
    string OperationName,
    object[]? OperationParameters)
{ }

public static class IdempotencyContext
{
    public static IdempotencyContext<TRequestDto> Create<TRequestDto>(
        BaroDbContext db,
        RequestDto<TRequestDto> request,
        Guid playerId,
        string operationName,
        object[]? operationParameters)
    {
        return new IdempotencyContext<TRequestDto>(
            db, request, playerId, operationName, operationParameters);
    }
}