using System.Net;

namespace BaroBackend.Domain.Common;

public class DomainException(
    DomainErrorCode errorCode, 
    string message,
    HttpStatusCode statusCode = HttpStatusCode.BadRequest)
    : Exception(message)
{
    public DomainErrorCode ErrorCode => errorCode;
    public HttpStatusCode StatusCode => statusCode;
}