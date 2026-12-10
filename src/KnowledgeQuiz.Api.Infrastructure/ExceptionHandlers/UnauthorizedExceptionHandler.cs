using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KnowledgeQuiz.Api.Infrastructure.ExceptionHandlers;

internal sealed class UnauthorizedExceptionHandler : IExceptionHandler
{
    private readonly ILogger<UnauthorizedExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public UnauthorizedExceptionHandler(ILogger<UnauthorizedExceptionHandler> logger, IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }
    
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not UnauthorizedAccessException unauthorizedException)
        {
            return false;
        }

        var traceId = ProblemDetailsResponse.GetTraceId(httpContext);
        _logger.LogWarning(unauthorizedException, "Unauthorized access. TraceId: {TraceId}", traceId);

        // UnauthorizedAccessException is also thrown for file system permissions and its message can include paths: show it only in Development.
        var detail = _environment.IsDevelopment()
            ? unauthorizedException.Message
            : "Authentication is required to access this resource.";

        await ProblemDetailsResponse.WriteAsync(
            httpContext,
            StatusCodes.Status401Unauthorized,
            "Unauthorized Request",
            detail,
            traceId,
            cancellationToken);

        return true;
    }
}