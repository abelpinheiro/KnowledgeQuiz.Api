using System.ComponentModel.DataAnnotations;

namespace KnowledgeQuiz.Api.Infrastructure.Data;

/// <summary>
/// Database connection settings. Bound from the "ConnectionStrings" configuration section
/// (environment variable <c>ConnectionStrings__Default</c>) and validated at startup (ADR-0005).
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";

    /// <summary>PostgreSQL connection string. Contains credentials: never log this value.</summary>
    [Required(ErrorMessage = "ConnectionStrings:Default is required.")]
    public string Default { get; init; } = string.Empty;
}
