using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaroBackend.Api;

public class DbUpdateExceptionHandler(IProblemDetailsService problemDetailsService) : 
    ExceptionHandler<DbUpdateException>(problemDetailsService)
{
    public override ProblemDetails CreateDetails(Exception exception)
    {
        return new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = exception.GetType().Name,
            // Don't expose the message (can reveal internals)
            Detail = exception.GetType().Name,
        };
    }
}
