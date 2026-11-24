using BaroBackend.Domain.Common;

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace BaroBackend.Api;

public class ExceptionHandler<T>(
    IProblemDetailsService problemDetailsService) :
    IExceptionHandler
    where T : Exception
{

    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken ct)
    {
        if (exception is not T)
        {
            return false;
        }

        context.Response.StatusCode = GetGetStatusCode(exception);

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = CreateDetails(exception)
        });
    }
    public virtual int GetGetStatusCode(Exception exception)
    {
        return StatusCodes.Status400BadRequest;
    }

    public virtual ProblemDetails CreateDetails(Exception exception)
    {
        return new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = exception.GetType().Name,
            // Don't expose the message (can reveal internals)
            Detail = exception.GetType().Name
        };
    }
}
