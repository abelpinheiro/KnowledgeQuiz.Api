using KnowledgeQuiz.Api.Domain.Entities;

namespace KnowledgeQuiz.Api.UnitTests.Domain;

public class UserTests
{
    [Theory]
    [InlineData("ana@example.com", "ana@example.com")]
    [InlineData("Ana@Example.COM", "ana@example.com")]
    [InlineData("  ana@example.com\t", "ana@example.com")]
    [InlineData("ÁNA@EXAMPLE.COM", "ána@example.com")]
    public void Normalizes_an_email_to_trimmed_lower_case(string email, string expected)
    {
        Assert.Equal(expected, User.NormalizeEmail(email));
    }

    [Fact]
    public void Normalizes_the_same_email_typed_differently_to_the_same_value()
    {
        Assert.Equal(User.NormalizeEmail("Ana@Example.com"), User.NormalizeEmail(" ana@EXAMPLE.com "));
    }
}
