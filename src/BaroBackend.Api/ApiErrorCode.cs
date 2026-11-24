namespace BaroBackend.Api;

public enum ApiErrorCode
{
    PlayerNameNotUnique,
    IdempotencyError,
    RequestDataIsNull,
    IdempotencyKeyMissing,
    IdempotencyPlayerMissing
}