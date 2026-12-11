namespace KnowledgeQuiz.Api.Infrastructure.Data;

/// <summary>
/// Thrown at startup when the database cannot be reached after the configured retries.
/// The message is safe to print: it never contains the connection string or server-provided text.
/// </summary>
public sealed class DatabaseUnavailableException(string message, Exception innerException)
    : Exception(message, innerException);
