using ClinicSpace.Application.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ClinicSpace.Api.Errors;

/// <summary>
/// Translates application exceptions into RFC 9457 problem details so the client gets a
/// consistent error shape, and unexpected errors never leak stack traces.
/// </summary>
public sealed partial class ApiExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails problem = exception switch
        {
            RequestValidationException validation => new ValidationProblemDetails(
                validation.Errors.ToDictionary(e => e.Key, e => e.Value))
            {
                Title = "Please correct the errors and try again.",
                Status = StatusCodes.Status400BadRequest,
            },
            NotFoundException => new ProblemDetails
            {
                Title = "Not found",
                Detail = exception.Message,
                Status = StatusCodes.Status404NotFound,
            },
            ForbiddenException => new ProblemDetails
            {
                Title = "Forbidden",
                Detail = exception.Message,
                Status = StatusCodes.Status403Forbidden,
            },
            ConcurrencyConflictException => new ProblemDetails
            {
                Title = "Conflict",
                Detail = exception.Message,
                Status = StatusCodes.Status409Conflict,
            },
            BadHttpRequestException bad => new ProblemDetails
            {
                Title = "Bad request",
                Detail = "The request could not be read. Check the data is in the expected format.",
                Status = bad.StatusCode,
            },
            _ => new ProblemDetails
            {
                Title = "Something went wrong",
                Detail = "An unexpected error occurred. Please try again later.",
                Status = StatusCodes.Status500InternalServerError,
            },
        };

        if (problem.Status >= 500)
        {
            LogUnhandled(logger, exception, httpContext.TraceIdentifier);
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception for request {TraceId}")]
    private static partial void LogUnhandled(ILogger logger, Exception exception, string traceId);
}
