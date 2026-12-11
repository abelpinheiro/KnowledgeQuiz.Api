using System.Text.Json;
using KnowledgeQuiz.Api.Infrastructure.Data;
using KnowledgeQuiz.Api.Infrastructure.DependencyInjection;
using KnowledgeQuiz.Api.Infrastructure.Observability;
using KnowledgeQuiz.Api.Infrastructure.Observability.Logging;
using KnowledgeQuiz.Api.Infrastructure.Seeding;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Add logging
builder.AddLogging(builder.Configuration);


// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });;

var allowedOriginsString = builder.Configuration["AllowedOrigins"];
var allowedOrigins = allowedOriginsString?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
        else
        {
            Console.WriteLine("AllowedOrigins is empty! You need to add at least one origin");
        }
    });
});

builder.Services.AddOpenApi();
builder.Services.InfrastructureServices(builder.Configuration, builder.Environment);

var port = Environment.GetEnvironmentVariable("PORT") ?? "5203";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var app = builder.Build();

// Validate every options class registered with ValidateOnStart now, before migrations and
// seeding touch the database. The host would only do it later, inside RunAsync.
try
{
    app.Services.GetRequiredService<IStartupValidator>().Validate();
}
catch (Exception ex) when (ex is OptionsValidationException or AggregateException)
{
    // The Serilog console sink is Development-only; stderr is what the hosting platform shows.
    foreach (var failure in ConfigurationFailures(ex))
    {
        Console.Error.WriteLine($"Invalid configuration: {failure}");
        Log.Fatal("Invalid configuration: {Failure}", failure);
    }

    await Log.CloseAndFlushAsync();
    return 1;
}

// Logger instance
var logger = app.Services.GetRequiredService<ILogger<Program>>();

logger.LogInformation("Application is starting...");

app.UseExceptionHandler();

try
{
    await app.SeedAsync(logger);
}
catch (DatabaseUnavailableException ex)
{
    // One readable line for the hosting platform; the exception itself went to the log in SeedAsync.
    Console.Error.WriteLine(ex.Message);
    await Log.CloseAndFlushAsync();
    return 1;
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    logger.LogInformation("Running in Development Environment");
    app.MapOpenApi();
    app.MapScalarApiReference();
    
    logger.LogInformation("HTTPS Redirection ENABLED (Development only)");
    //app.UseHttpsRedirection();
}

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapPrometheusScrapingEndpoint();

app.UseObservabilityEndpoints();

app.MapFallback(() => Results.NotFound("Endpoint not found."));
app.MapGet("/", () => "API Online");

await app.RunAsync();
return 0;

// Failure messages name the setting, never its value.
static IEnumerable<string> ConfigurationFailures(Exception exception) => exception switch
{
    OptionsValidationException options => options.Failures,
    AggregateException aggregate => aggregate.InnerExceptions.SelectMany(ConfigurationFailures),
    _ => [exception.Message]
};
