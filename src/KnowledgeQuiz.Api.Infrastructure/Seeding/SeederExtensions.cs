using KnowledgeQuiz.Api.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KnowledgeQuiz.Api.Infrastructure.Seeding;

public static class SeederExtensions
{
    /// <summary>
    /// Routine to seed essential data for the application, guaranteeing that
    /// during initialization the database has standard content data
    /// and preventing runtime failures due to the absence of them.
    /// </summary>
    /// <param name="app">Instance of an ASP.NET application</param>
    /// <param name="logger"></param>
    /// <exception cref="DatabaseUnavailableException">The database could not be reached after the retries.</exception>
    public static async Task SeedAsync(this IHost app, ILogger logger)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var services = scope.ServiceProvider;
            var db = services.GetRequiredService<AppDbContext>();
            var config = services.GetRequiredService<IConfiguration>();

            // Npgsql's migrator reads the migration history before entering the execution strategy, so
            // without this wrapper the first connection of every startup would never be retried.
            // The seeders are idempotent, so running the whole block again is safe.
            var strategy = db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                // Entities added by a failed attempt are still tracked; drop them so a retry does not insert them twice.
                db.ChangeTracker.Clear();

                await db.Database.MigrateAsync();

                logger.LogInformation("Starting role seeding...");
                await RoleSeeder.EnsureSystemRolesExistAsync(db, logger);

                logger.LogInformation("Starting Admin User Seeding...");
                await UserSeeder.EnsureAdminUserExistsAsync(db, config, logger);
            });

            logger.LogInformation("Database seeding completed successfully");
        }
        catch (Exception ex) when (DatabaseConnectionFailure.Describe(ex) is { } reason)
        {
            logger.LogCritical(ex, "Could not connect to the database: {Reason}", reason);
            throw new DatabaseUnavailableException($"Could not connect to the database: {reason}.", ex);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during database seeding");
            throw;
        }
    }
}