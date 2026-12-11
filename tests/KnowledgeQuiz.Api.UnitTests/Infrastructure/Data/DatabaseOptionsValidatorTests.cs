using KnowledgeQuiz.Api.Infrastructure.Data;

namespace KnowledgeQuiz.Api.UnitTests.Infrastructure.Data;

public class DatabaseOptionsValidatorTests
{
    private const string Secret = "s3cr3t-p4ss";

    private static readonly DatabaseOptionsValidator Validator = new();

    private static Microsoft.Extensions.Options.ValidateOptionsResult Validate(string connectionString) =>
        Validator.Validate(null, new DatabaseOptions { Default = connectionString });

    [Fact]
    public void Accepts_a_key_value_connection_string_with_host_and_database()
    {
        var result = Validate($"Host=localhost;Port=5432;Database=quiz;Username=app;Password={Secret};SSL Mode=Require");

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData($"\"Host=localhost;Database=quiz;Username=app;Password={Secret}\"")]
    [InlineData($"'Host=localhost;Database=quiz;Username=app;Password={Secret}'")]
    [InlineData($"postgres://app:{Secret}@localhost:5432/quiz")]
    [InlineData($"Host=localhost;Database=quiz;Port=not-a-number;Password={Secret}")]
    public void Rejects_a_string_that_is_not_a_key_value_connection_string(string connectionString)
    {
        var result = Validate(connectionString);

        Assert.True(result.Failed);
        Assert.Contains("ConnectionStrings:Default is not a valid", result.FailureMessage);
        Assert.DoesNotContain(Secret, result.FailureMessage);
    }

    [Fact]
    public void Rejects_a_connection_string_without_host()
    {
        var result = Validate($"Database=quiz;Username=app;Password={Secret}");

        Assert.True(result.Failed);
        Assert.Equal(["ConnectionStrings:Default has no Host."], result.Failures);
    }

    [Fact]
    public void Rejects_a_connection_string_without_database()
    {
        var result = Validate($"Host=localhost;Username=app;Password={Secret}");

        Assert.True(result.Failed);
        Assert.Equal(["ConnectionStrings:Default has no Database."], result.Failures);
    }

    [Fact]
    public void Reports_every_missing_part_at_once()
    {
        var result = Validate($"Username=app;Password={Secret}");

        Assert.Equal(
            ["ConnectionStrings:Default has no Host.", "ConnectionStrings:Default has no Database."],
            result.Failures);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Leaves_a_missing_value_to_the_required_attribute(string connectionString)
    {
        var result = Validate(connectionString);

        Assert.True(result.Skipped);
    }
}
