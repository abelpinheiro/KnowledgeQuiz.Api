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

    /// <summary>
    /// The form an email is stored and looked up in: trimmed and lower case. An email identifies
    /// one account regardless of how it is typed, and the unique index on <see cref="Email"/>
    /// relies on every write going through this method.
    /// </summary>
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}