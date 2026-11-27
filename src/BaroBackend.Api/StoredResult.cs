using BaroBackend.Api.Idempotency;
using BaroBackend.Domain.Metagame;

namespace BaroBackend.Api;

public sealed class StoredResult(
    ProcessedOperation operation) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        var response = httpContext.Response;
        response.StatusCode = operation.StatusCode;
        response.Headers[IdempotencyHelpers.IdempotentReplayed] = "true";

        if (operation.ResponseLocation is not null)
        {
            response.Headers.Location = operation.ResponseLocation;
        }

        if (operation.ResponseBody is not null)
        {
            response.ContentType = "application/json; charset=utf-8";
            await response.WriteAsync(operation.ResponseBody, httpContext.RequestAborted);
        }
    }
}
