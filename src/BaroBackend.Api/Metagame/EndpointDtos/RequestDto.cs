namespace BaroBackend.Api.Metagame.EndpointDtos;

public record RequestDto<TData>(Guid IdempotencyKey, TData? Data) {}
public record RequestDto(Guid IdempotencyKey)
{
    public static RequestDto<TData> Create<TData>(Guid guid, TData dto)
    {
        return new RequestDto<TData>(guid, dto);
    }

    public RequestDto<EmptyDto> AsGeneric()
    {
        return new(IdempotencyKey, null);
    }
}