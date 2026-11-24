using BaroBackend.Domain.Common;

using Microsoft.AspNetCore.Mvc;

namespace BaroBackend.Api;

public class DomainExceptionHandler(IProblemDetailsService problemDetailsService) :
    ExceptionHandler<DomainException>(problemDetailsService)
{
    public override int GetGetStatusCode(Exception exception)
    {
        return exception is not DomainException domainException ? 
            base.GetGetStatusCode(exception) : 
            (int)domainException.StatusCode;
    }

    public override ProblemDetails CreateDetails(Exception exception)
    {
        if (exception is not DomainException domainException)
        {
            return base.CreateDetails(exception);
        }

        return new ProblemDetails
        {
            Status = GetGetStatusCode(exception),
            Title = $"{nameof(DomainException)}:{domainException.ErrorCode}",
            Detail = domainException.Message,
        };
    }
}
