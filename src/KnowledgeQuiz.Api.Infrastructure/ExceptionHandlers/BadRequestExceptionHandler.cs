using KnowledgeQuiz.Api.Application.DTOs;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KnowledgeQuiz.Api.Infrastructure.ExceptionHandlers;

internal sealed class BadRequestExceptionHandler : IExceptionHandler
{
    private readonly ILogger<BadRequestExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public BadRequestExceptionHandler(ILogger<BadRequestExceptionHandler> logger, IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }
    
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException badRequestException)
        {
            return false;
        }

        var traceId = ProblemDetailsResponse.GetTraceId(httpContext);
        _logger.LogWarning(
            badRequestException,
            "Bad request ({StatusCode}). TraceId: {TraceId}",
            badRequestException.StatusCode,
            traceId);

        // The exception carries the right status (400, 413, ...): use it instead of the default 500.
        httpContext.Response.StatusCode = badRequestException.StatusCode;

        var message = _environment.IsDevelopment()
            ? badRequestException.Message
            : "The request could not be processed.";

        await httpContext.Response.WriteAsJsonAsync(ApiResponse<string>.Fail(message), cancellationToken);

        return true;
    }
}