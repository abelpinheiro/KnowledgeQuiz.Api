using KnowledgeQuiz.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KnowledgeQuiz.Api.Infrastructure.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    /// <summary>Name of the unique index on the email, as EF Core generates it.</summary>
    public const string EmailIndexName = "IX_users_Email";

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(x => x.Id);

        // One account per email. Emails are stored normalized (User.NormalizeEmail), so a plain index
        // is case-insensitive in practice. Anonymous players have no email: PostgreSQL allows any
        // number of NULLs in a unique index.
        builder.HasIndex(x => x.Email).IsUnique().HasDatabaseName(EmailIndexName);
    }
}