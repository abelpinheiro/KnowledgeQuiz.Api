using System.Text;
using KnowledgeQuiz.Api.Application.Contracts;
using KnowledgeQuiz.Api.Infrastructure.Authentication;
using KnowledgeQuiz.Api.Infrastructure.Data;
using KnowledgeQuiz.Api.Infrastructure.ExceptionHandlers;
using KnowledgeQuiz.Api.Infrastructure.Observability;
using KnowledgeQuiz.Api.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Serilog;

namespace KnowledgeQuiz.Api.Infrastructure.DependencyInjection;

public static class ServiceContainer
{
    public static IServiceCollection InfrastructureServices(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        Log.Information("Starting InfrastructureServices configuration");
        services
            .AddJwtAuthentication()
            .AddDatabase()
            .AddObservability(configuration, environment)
            .AddRepositories()
            .AddExceptionHandlers();

        return services;
    }

    private static IServiceCollection AddExceptionHandlers(this IServiceCollection services)
    {
        Log.Information("Configuring exception handlers");
        services.AddExceptionHandler<UnauthorizedExceptionHandler>();
        services.AddExceptionHandler<BadRequestExceptionHandler>();
        services.AddExceptionHandler<NotFoundExceptionHandler>();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddProblemDetails();
        Log.Information("Exception handlers configured");
        return services;
    }
    
    private static IServiceCollection AddDatabase(this IServiceCollection services)
    {
        Log.Information("Configuring database context with PostgreSQL provider");

        services.AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<DatabaseOptions>, DatabaseOptionsValidator>();

        // Retry transient failures: the free Neon compute scales to zero, and the first connection after
        // an idle period can fail while it wakes up. The bounds keep a database that is really down from
        // holding the startup for minutes (EF's defaults are 6 retries, up to 30 s each).
        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
            options.UseNpgsql(serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value.Default,
                b => b
                    .MigrationsAssembly(typeof(ServiceContainer).Assembly.FullName)
                    .EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorCodesToAdd: null)));
        
        Log.Information("Database configured");
        return services;
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        Log.Information("Configuring DI repositories");
        services.AddScoped<IUserRepository, UserRepository>();
        Log.Information("DI repositories configured");
        return services;
    }


    private static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        Log.Information("Configuring JWT Authentication");

        // bind and validate the JWT settings; the host refuses to start if they are invalid.
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                options => Encoding.UTF8.GetByteCount(options.Key) >= JwtOptions.MinimumKeyBytes,
                $"Jwt:Key must be at least {JwtOptions.MinimumKeyBytes} bytes (256 bits) for HS256.")
            .ValidateOnStart();

        // JwtBearer reads named options (one per scheme). Configure them from the
        // validated JwtOptions instead of reading IConfiguration a second time.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                var settings = jwt.Value;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = settings.Issuer,
                    ValidAudience = settings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key))
                };
            });

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer();
        
        services.AddAuthorization();
        Log.Information("JWT Authentication configured");
        return services;
    }
}