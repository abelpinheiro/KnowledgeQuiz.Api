using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KnowledgeQuiz.Api.Infrastructure.Migrations
{
    /// <summary>
    /// KQ-009: a date of birth is a calendar date, not an instant. Converts the column from
    /// <c>timestamp with time zone</c> to <c>date</c>.
    /// </summary>
    /// <remarks>
    /// The conversion is written by hand: the scaffolded ALTER COLUMN lets PostgreSQL convert with the
    /// session's time zone, so the same value could become a different day depending on the server.
    /// Every value is read as UTC instead, which is how Npgsql wrote it.
    /// </remarks>
    public partial class DateOfBirthAsDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                ALTER TABLE users
                    ALTER COLUMN "DateOfBirth" TYPE date
                    USING ("DateOfBirth" AT TIME ZONE 'UTC')::date;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                ALTER TABLE users
                    ALTER COLUMN "DateOfBirth" TYPE timestamp with time zone
                    USING ("DateOfBirth"::timestamp AT TIME ZONE 'UTC');
                """);
        }
    }
}
