using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KnowledgeQuiz.Api.Infrastructure.Migrations
{
    /// <summary>
    /// KQ-015: one account per email. Normalizes the stored emails exactly as
    /// <c>User.NormalizeEmail</c> does (space, tab, CR and LF trimmed; A-Z lowered) and adds a unique
    /// index on them.
    /// </summary>
    /// <remarks>
    /// <c>COLLATE "C"</c> makes <c>lower()</c> touch A-Z only, whatever the database's collation. With
    /// the default collation it would also lower letters such as "Á" or "İ", differently from .NET, and
    /// an account whose stored email no longer matches what the code computes cannot log in.
    /// </remarks>
    /// <remarks>
    /// If two existing accounts share an email once normalized, the migration stops with an error
    /// instead of choosing which account to keep: that is a decision for a person, made case by case.
    /// EF Core runs the migration in a transaction, so nothing is changed when it stops.
    /// </remarks>
    public partial class UniqueNormalizedEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DO $$
                DECLARE
                    duplicated integer;
                BEGIN
                    SELECT count(*) INTO duplicated
                    FROM (
                        SELECT lower(btrim("Email", E' \t\r\n') COLLATE "C")
                        FROM users
                        WHERE "Email" IS NOT NULL
                        GROUP BY 1
                        HAVING count(*) > 1
                    ) AS duplicates;

                    IF duplicated > 0 THEN
                        RAISE EXCEPTION 'KQ-015: % email(s) belong to more than one account once normalized. Resolve them by hand before applying this migration.', duplicated;
                    END IF;
                END
                $$;
                """);

            migrationBuilder.Sql(
                """
                UPDATE users
                SET "Email" = lower(btrim("Email", E' \t\r\n') COLLATE "C")
                WHERE "Email" IS NOT NULL AND "Email" <> lower(btrim("Email", E' \t\r\n') COLLATE "C");
                """);

            migrationBuilder.CreateIndex(
                name: "IX_users_Email",
                table: "users",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The original casing is not kept, so only the index can be undone.
            migrationBuilder.DropIndex(
                name: "IX_users_Email",
                table: "users");
        }
    }
}
