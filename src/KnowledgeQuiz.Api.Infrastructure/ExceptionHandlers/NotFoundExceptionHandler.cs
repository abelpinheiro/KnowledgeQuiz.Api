using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KnowledgeQuiz.Api.Infrastructure.ExceptionHandlers;

internal sealed class NotFoundExceptionHandler : IExceptionHandler
{
    private readonly ILogger<NotFoundExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public NotFoundExceptionHandler(ILogger<NotFoundExceptionHandler> logger, IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }
    
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not KeyNotFoundException notFoundException)
        {
            return false;
        }

        var traceId = ProblemDetailsResponse.GetTraceId(httpContext);
        _logger.LogWarning(notFoundException, "Resource not found. TraceId: {TraceId}", traceId);

        // KeyNotFoundException messages come from the BCL and libraries and may include keys: show them only in Development.
        var detail = _environment.IsDevelopment()
            ? notFoundException.Message
            : "The requested resource was not found.";

        await ProblemDetailsResponse.WriteAsync(
            httpContext,
            StatusCodes.Status404NotFound,
            "Not Found",
            detail,
            traceId,
            cancellationToken);

        return true;
    }
}