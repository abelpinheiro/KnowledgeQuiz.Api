using KnowledgeQuiz.Api.Infrastructure.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace KnowledgeQuiz.Api.UnitTests.Infrastructure.DependencyInjection;

/// <summary>
/// Runs the startup validation the way Program.cs does, through the real service registration,
/// so that removing a validator from the container fails a test.
/// </summary>
public class StartupValidationTests
{
    private const string ValidConnectionString = "Host=localhost;Database=quiz;Username=app;Password=s3cr3t";

    private static IStartupValidator BuildStartupValidator(string connectionString)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = connectionString,
                ["Jwt:Key"] = new string('k', 32),
                ["Jwt:Issuer"] = "knowledge-quiz",
                ["Jwt:Audience"] = "knowledge-quiz",
                // Read by the telemetry setup; in the app they come from appsettings.json.
                ["ServiceName"] = "KnowledgeQuiz.Api",
                ["ServiceVersion"] = "1.0.0",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.InfrastructureServices(configuration, new TestHostEnvironment());

        return services.BuildServiceProvider().GetRequiredService<IStartupValidator>();
    }

    [Fact]
    public void Passes_with_a_valid_configuration()
    {
        var exception = Record.Exception(() => BuildStartupValidator(ValidConnectionString).Validate());

        Assert.Null(exception);
    }

    [Fact]
    public void Rejects_a_quoted_connection_string()
    {
        var validator = BuildStartupValidator($"\"{ValidConnectionString}\"");

        var exception = Assert.Throws<OptionsValidationException>(validator.Validate);

        Assert.Contains(exception.Failures, failure => failure.StartsWith("ConnectionStrings:Default is not a valid"));
    }

    [Fact]
    public void Rejects_a_connection_string_without_host()
    {
        var validator = BuildStartupValidator("Database=quiz;Username=app;Password=s3cr3t");

        var exception = Assert.Throws<OptionsValidationException>(validator.Validate);

        Assert.Contains("ConnectionStrings:Default has no Host.", exception.Failures);
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "KnowledgeQuiz.Api.UnitTests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
