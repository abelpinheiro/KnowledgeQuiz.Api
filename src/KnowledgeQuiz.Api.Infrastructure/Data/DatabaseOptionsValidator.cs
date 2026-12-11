using Microsoft.Extensions.Options;
using Npgsql;

namespace KnowledgeQuiz.Api.Infrastructure.Data;

/// <summary>
/// Checks that <c>ConnectionStrings:Default</c> is a key-value Npgsql connection string that names
/// a host and a database (ADR-0005). Its presence is checked by the data annotations on
/// <see cref="DatabaseOptions"/>.
/// </summary>
/// <remarks>
/// Failure messages name the setting and what is wrong with it, never the value: it holds credentials.
/// </remarks>
public sealed class DatabaseOptionsValidator : IValidateOptions<DatabaseOptions>
{
    public ValidateOptionsResult Validate(string? name, DatabaseOptions options)
    {
        // [Required] already reports a missing value; reporting it twice adds nothing.
        if (string.IsNullOrWhiteSpace(options.Default))
        {
            return ValidateOptionsResult.Skip;
        }

        NpgsqlConnectionStringBuilder builder;
        try
        {
            builder = new NpgsqlConnectionStringBuilder(options.Default);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or InvalidCastException or OverflowException)
        {
            // The exception message can quote part of the value, so it is not passed on.
            return ValidateOptionsResult.Fail(
                "ConnectionStrings:Default is not a valid key-value PostgreSQL connection string " +
                "(expected Host=...;Database=...;Username=...;Password=..., without surrounding quotes or a postgres:// URI).");
        }

        var failures = new List<string>();
        if (string.IsNullOrWhiteSpace(builder.Host))
        {
            failures.Add("ConnectionStrings:Default has no Host.");
        }

        if (string.IsNullOrWhiteSpace(builder.Database))
        {
            failures.Add("ConnectionStrings:Default has no Database.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
