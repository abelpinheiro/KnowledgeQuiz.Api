using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace KnowledgeQuiz.Api.Infrastructure.ExceptionHandlers;

/// <summary>
/// Response writing shared by the exception handlers.
/// </summary>
internal static class ProblemDetailsResponse
{
    /// <summary>
    /// Id returned to the client and written to the log, so a reported error can be found in the logs.
    /// </summary>
    public static string GetTraceId(HttpContext httpContext) =>
        Activity.Current?.Id ?? httpContext.TraceIdentifier;

    public static async Task WriteAsync(
        HttpContext httpContext,
        int status,
        string title,
        string detail,
        string traceId,
        CancellationToken cancellationToken)
    {
        var problemDetails = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail
        };
        problemDetails.Extensions["traceId"] = traceId;

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
    }
}
