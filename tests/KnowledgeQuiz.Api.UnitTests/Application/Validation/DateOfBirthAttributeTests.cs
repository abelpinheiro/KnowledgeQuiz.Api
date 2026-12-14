using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using KnowledgeQuiz.Api.Application.DTOs;

namespace KnowledgeQuiz.Api.UnitTests.Application.Validation;

public class DateOfBirthAttributeTests
{
    // A property, not a cached field: a run that crosses midnight UTC must compare against the same
    // "today" the attribute uses.
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static List<ValidationResult> Validate(DateOnly? dateOfBirth)
    {
        var request = new RegisterUserRequest
        {
            Name = "Ana",
            Email = "ana@example.com",
            Password = "a-password",
            ConfirmPassword = "a-password",
            DateOfBirth = dateOfBirth
        };

        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results;
    }

    public static TheoryData<DateOnly?> ValidDates => new()
    {
        null,
        new DateOnly(2000, 1, 1),
        new DateOnly(1900, 1, 1),
    };

    [Theory]
    [MemberData(nameof(ValidDates))]
    public void Accepts_a_plausible_or_missing_date_of_birth(DateOnly? dateOfBirth)
    {
        Assert.Empty(Validate(dateOfBirth));
    }

    [Fact]
    public void Accepts_today()
    {
        Assert.Empty(Validate(Today));
    }

    [Fact]
    public void Rejects_a_date_in_the_future()
    {
        var result = Assert.Single(Validate(Today.AddDays(1)));

        Assert.Equal("DateOfBirth cannot be in the future.", result.ErrorMessage);
        Assert.Equal([nameof(RegisterUserRequest.DateOfBirth)], result.MemberNames);
    }

    [Fact]
    public void Rejects_a_date_before_1900()
    {
        var result = Assert.Single(Validate(new DateOnly(1899, 12, 31)));

        Assert.Equal("DateOfBirth cannot be before 1900-01-01.", result.ErrorMessage);
    }

    [Fact]
    public void Reads_the_json_date_the_client_sends_as_a_calendar_date()
    {
        var request = JsonSerializer.Deserialize<RegisterUserRequest>(
            """{"name":"Ana","email":"ana@example.com","password":"p","confirmPassword":"p","dateOfBirth":"2000-01-01"}""",
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Equal(new DateOnly(2000, 1, 1), request!.DateOfBirth);
    }
}
