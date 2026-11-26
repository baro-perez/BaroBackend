using System.Net;

namespace BaroBackend.Api;

public class ApiException(
    ApiErrorCode errorCode,
    string message,
    HttpStatusCode? statusCode = null)
    : Exception(message)
{
    public ApiErrorCode ErrorCode => errorCode;
    public HttpStatusCode StatusCode => statusCode ?? GetDefaultHttpStatusCode(errorCode);

    public static HttpStatusCode GetDefaultHttpStatusCode(ApiErrorCode errorCode)
    {
        return errorCode switch
        {
            ApiErrorCode.IdempotencyError => HttpStatusCode.InternalServerError,
            ApiErrorCode.NoDataInCatalog => HttpStatusCode.InternalServerError,
            ApiErrorCode.PlayerNotFound => HttpStatusCode.NotFound,
            ApiErrorCode.PlayerHeroNotFound => HttpStatusCode.NotFound,
            ApiErrorCode.HeroAlreadyUnlocked => HttpStatusCode.Conflict,
            ApiErrorCode.NotEnoughResources => HttpStatusCode.UnprocessableEntity,
            _ => HttpStatusCode.BadRequest,
        };
    }
}
