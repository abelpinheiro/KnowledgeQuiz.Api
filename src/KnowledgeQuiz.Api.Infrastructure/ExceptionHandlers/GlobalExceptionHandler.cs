using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KnowledgeQuiz.Api.Infrastructure.ExceptionHandlers;

internal sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }
    
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var traceId = ProblemDetailsResponse.GetTraceId(httpContext);
        _logger.LogError(exception, "Unhandled exception. TraceId: {TraceId}", traceId);

        // Exception messages can expose internals (SQL, table names, values): show them only in Development.
        var detail = _environment.IsDevelopment()
            ? exception.Message
            : "An unexpected error occurred.";

        await ProblemDetailsResponse.WriteAsync(
            httpContext,
            StatusCodes.Status500InternalServerError,
            "Server Error",
            detail,
            traceId,
            cancellationToken);

        return true;
    }
}