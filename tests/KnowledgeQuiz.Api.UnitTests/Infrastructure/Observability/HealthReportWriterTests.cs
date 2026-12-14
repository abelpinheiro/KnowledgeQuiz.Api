using System.Text.Json;
using KnowledgeQuiz.Api.Infrastructure.Observability.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KnowledgeQuiz.Api.UnitTests.Infrastructure.Observability;

public class HealthReportWriterTests
{
    // What Npgsql reports when the password is wrong: it names the database user.
    private const string ServerMessage = "28P01: password authentication failed for user \"neondb_owner\"";

    private static HealthReport Report(HealthStatus status, string? description = null, Exception? exception = null) =>
        new(
            new Dictionary<string, HealthReportEntry>
            {
                ["PostgreSQL"] = new(status, description, TimeSpan.FromMilliseconds(12), exception, data: null)
            },
            TimeSpan.FromMilliseconds(12));

    private static async Task<(string Raw, JsonElement Check)> WriteAsync(HealthReport report, bool includeDetails)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await HealthReportWriter.WriteAsync(context, report, includeDetails);

        context.Response.Body.Position = 0;
        var raw = await new StreamReader(context.Response.Body).ReadToEndAsync();
        var check = JsonDocument.Parse(raw).RootElement.GetProperty("checks")[0];
        return (raw, check);
    }

    [Fact]
    public async Task Hides_the_server_message_of_a_failing_check_outside_development()
    {
        var report = Report(HealthStatus.Unhealthy, ServerMessage, new InvalidOperationException(ServerMessage));

        var (raw, check) = await WriteAsync(report, includeDetails: false);

        Assert.DoesNotContain("neondb_owner", raw);
        Assert.DoesNotContain("28P01", raw);
        Assert.Equal("Unhealthy", check.GetProperty("status").GetString());
        Assert.Equal(HealthReportWriter.FailureDescription, check.GetProperty("description").GetString());
        Assert.Equal(JsonValueKind.Null, check.GetProperty("exception").ValueKind);
    }

    [Fact]
    public async Task Writes_no_description_for_a_healthy_check_outside_development()
    {
        var (_, check) = await WriteAsync(Report(HealthStatus.Healthy, "connected to db-host:5432"), includeDetails: false);

        Assert.Equal("Healthy", check.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, check.GetProperty("description").ValueKind);
    }

    [Fact]
    public async Task Shows_the_detail_in_development()
    {
        var report = Report(HealthStatus.Unhealthy, ServerMessage, new InvalidOperationException(ServerMessage));

        var (_, check) = await WriteAsync(report, includeDetails: true);

        Assert.Equal(ServerMessage, check.GetProperty("description").GetString());
        Assert.Equal(ServerMessage, check.GetProperty("exception").GetString());
    }

    [Fact]
    public async Task Keeps_the_overall_status_and_check_name()
    {
        var context = new DefaultHttpContext { Response = { Body = new MemoryStream() } };

        await HealthReportWriter.WriteAsync(context, Report(HealthStatus.Degraded), includeDetails: false);

        context.Response.Body.Position = 0;
        var root = JsonDocument.Parse(context.Response.Body).RootElement;
        Assert.Equal("application/json", context.Response.ContentType);
        Assert.Equal("Degraded", root.GetProperty("status").GetString());
        Assert.Equal("PostgreSQL", root.GetProperty("checks")[0].GetProperty("name").GetString());
    }
}
