using System.ComponentModel.DataAnnotations;

namespace KnowledgeQuiz.Api.Infrastructure.Authentication;

/// <summary>
/// Settings used to issue and validate JWT access tokens.
/// Bound from the "Jwt" configuration section (environment variables <c>Jwt__Key</c>,
/// <c>Jwt__Issuer</c>, <c>Jwt__Audience</c>) and validated at startup (ADR-0005).
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HS256 needs a key of at least 256 bits. Checked in bytes, not characters.</summary>
    public const int MinimumKeyBytes = 32;

    /// <summary>Symmetric signing key (HS256). Never log this value.</summary>
    [Required(ErrorMessage = "Jwt:Key is required.")]
    public string Key { get; init; } = string.Empty;

    [Required(ErrorMessage = "Jwt:Issuer is required.")]
    public string Issuer { get; init; } = string.Empty;

    [Required(ErrorMessage = "Jwt:Audience is required.")]
    public string Audience { get; init; } = string.Empty;
}
