using Microsoft.AspNetCore.Mvc;

namespace BaroBackend.Api;

public class ApiExceptionHandler(IProblemDetailsService problemDetailsService) :
    ExceptionHandler<ApiException>(problemDetailsService)
{
    public override int GetGetStatusCode(Exception exception)
    {
        return exception is not ApiException apiException ?
            base.GetGetStatusCode(exception) :
            (int)apiException.StatusCode;
    }

    public override ProblemDetails CreateDetails(Exception exception)
    {
        if (exception is not ApiException apiException)
        {
            return base.CreateDetails(exception);
        }

        return new ProblemDetails
        {
            Status = GetGetStatusCode(exception),
            Title = $"{nameof(ApiException)}:{apiException.ErrorCode}",
            Detail = apiException.Message,
        };
    }
}