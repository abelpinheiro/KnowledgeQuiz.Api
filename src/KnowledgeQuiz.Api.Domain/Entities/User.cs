namespace KnowledgeQuiz.Api.Domain.Entities;

public class User
{
    public int Id { get; set; }
    public bool IsAnonymous { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
    /// <summary>Calendar date of birth: no time of day and no time zone.</summary>
    public DateOnly? DateOfBirth { get; set; }

    public int? RoleId { get; set; }
    public Role? Role { get; set; }

    /// <summary>The characters <see cref="NormalizeEmail"/> trims.</summary>
    public static readonly char[] EmailTrimCharacters = [' ', '\t', '\r', '\n'];

    /// <summary>
    /// The form an email is stored and looked up in: <see cref="EmailTrimCharacters"/> trimmed and
    /// ASCII letters in lower case. An email identifies one account regardless of how it is typed,
    /// and the unique index on <see cref="Email"/> relies on every write going through this method.
    /// </summary>
    /// <remarks>
    /// Only A-Z are lowered, on purpose. Unicode case mapping differs between .NET and PostgreSQL's
    /// <c>lower()</c> (which also depends on the database collation): with it, the migration that
    /// normalized the stored emails and this method could disagree, locking an account out. The
    /// migration uses <c>lower(... COLLATE "C")</c>, which also lowers A-Z only, so both sides are
    /// identical by construction. The cost: "ÁNA@x.com" and "ána@x.com" are distinct emails.
    /// </remarks>
    public static string NormalizeEmail(string email)
    {
        var trimmed = email.Trim(EmailTrimCharacters);
        return string.Create(trimmed.Length, trimmed, static (destination, source) =>
        {
            for (var i = 0; i < source.Length; i++)
            {
                var c = source[i];
                destination[i] = char.IsAsciiLetterUpper(c) ? (char)(c + ('a' - 'A')) : c;
            }
        });
    }
}