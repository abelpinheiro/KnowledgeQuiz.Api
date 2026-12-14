using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KnowledgeQuiz.Api.Infrastructure.Observability.HealthChecks;

/// <summary>
/// Writes the JSON body of <c>/api/health</c>.
/// </summary>
/// <remarks>
/// The endpoint is public. A failing check's description and exception carry the server's own words,
/// such as <c>password authentication failed for user "..."</c> or the database's address, so they are
/// written only when <c>includeDetails</c> is true (Development). Otherwise a failing check gets a
/// fixed description; the detail is in the application log.
/// </remarks>
public static class HealthReportWriter
{
    public const string FailureDescription = "Check failed. See the application log for details.";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static Task WriteAsync(HttpContext context, HealthReport report, bool includeDetails)
    {
        context.Response.ContentType = "application/json";

        var body = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                description = includeDetails ? entry.Value.Description : PublicDescription(entry.Value),
                duration = entry.Value.Duration.ToString(),
                exception = includeDetails ? entry.Value.Exception?.Message : null
            })
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(body, SerializerOptions));
    }

    private static string? PublicDescription(HealthReportEntry entry) =>
        entry.Status == HealthStatus.Healthy ? null : FailureDescription;
}
