using KnowledgeQuiz.Api.Domain.Entities;

namespace KnowledgeQuiz.Api.UnitTests.Domain;

public class UserTests
{
    [Theory]
    [InlineData("ana@example.com", "ana@example.com")]
    [InlineData("Ana@Example.COM", "ana@example.com")]
    [InlineData("  ana@example.com\t", "ana@example.com")]
    [InlineData("\r\nana@example.com\n", "ana@example.com")]
    public void Trims_and_lowers_an_ascii_email(string email, string expected)
    {
        Assert.Equal(expected, User.NormalizeEmail(email));
    }

    [Fact]
    public void Normalizes_the_same_email_typed_differently_to_the_same_value()
    {
        Assert.Equal(User.NormalizeEmail("Ana@Example.com"), User.NormalizeEmail(" ana@EXAMPLE.com "));
    }

    // The migration normalizes stored emails with lower(... COLLATE "C"), which lowers A-Z only and
    // trims space, tab, CR and LF only. These cases pin the code to the same rule, so a stored email
    // and the email the code computes never disagree.
    [Theory]
    [InlineData("ÁNA@example.com", "Ána@example.com")]           // non-ASCII letter kept as typed
    [InlineData("İnfo@example.com", "İnfo@example.com")] // Turkish dotted capital I
    [InlineData("Kate@example.com", "Kate@example.com")] // Kelvin sign is not the letter K
    [InlineData("ana@example.com ", "ana@example.com ")] // no-break space is not trimmed
    public void Lowers_ascii_letters_only_and_trims_ascii_whitespace_only(string email, string expected)
    {
        Assert.Equal(expected, User.NormalizeEmail(email));
    }
}
