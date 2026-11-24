using System.Net;

namespace BaroBackend.Api;

public class ApiException(
    ApiErrorCode errorCode,
    string message,
    HttpStatusCode statusCode = HttpStatusCode.BadRequest)
    : Exception(message)
{
    public ApiErrorCode ErrorCode => errorCode;
    public HttpStatusCode StatusCode => statusCode;
}
