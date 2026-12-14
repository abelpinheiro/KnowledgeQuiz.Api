using System.ComponentModel.DataAnnotations;

namespace KnowledgeQuiz.Api.Application.Validation;

/// <summary>
/// Accepts a plausible date of birth: not in the future and not before <see cref="Earliest"/>.
/// A null value passes; combine with <see cref="RequiredAttribute"/> when the date is mandatory.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class DateOfBirthAttribute : ValidationAttribute
{
    public static readonly DateOnly Earliest = new(1900, 1, 1);

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        var memberNames = validationContext.MemberName is { } name ? new[] { name } : null;

        if (value is not DateOnly date)
        {
            return new ValidationResult($"{validationContext.DisplayName} must be a date.", memberNames);
        }

        // "Today" in UTC: the API has no notion of the caller's time zone, and a birth date never needs
        // to be more precise than a day.
        if (date > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return new ValidationResult($"{validationContext.DisplayName} cannot be in the future.", memberNames);
        }

        if (date < Earliest)
        {
            return new ValidationResult(
                $"{validationContext.DisplayName} cannot be before {Earliest:yyyy-MM-dd}.", memberNames);
        }

        return ValidationResult.Success;
    }
}
