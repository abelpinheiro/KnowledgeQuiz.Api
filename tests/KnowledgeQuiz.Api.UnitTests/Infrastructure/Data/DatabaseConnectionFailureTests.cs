using System.Net.Sockets;
using System.Security.Authentication;
using KnowledgeQuiz.Api.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace KnowledgeQuiz.Api.UnitTests.Infrastructure.Data;

public class DatabaseConnectionFailureTests
{
    private static PostgresException ServerError(string sqlState) =>
        new("server message", "FATAL", "FATAL", sqlState);

    // What Npgsql throws when it cannot open the connection, and what EF throws once the retries run out.
    private static Exception AfterRetries(Exception cause) =>
        new RetryLimitExceededException("retries exhausted", new NpgsqlException("Failed to connect", cause));

    public static TheoryData<Exception, string> ConnectionFailures => new()
    {
        // A failed DNS lookup reaches the caller as a bare SocketException: Npgsql does not wrap it,
        // and EF's strategy does not retry it.
        { new SocketException((int)SocketError.HostNotFound), "the host name could not be resolved" },
        { new SocketException((int)SocketError.TryAgain), "the host name could not be resolved" },
        { AfterRetries(new SocketException((int)SocketError.ConnectionRefused)), "the server could not be reached" },
        { AfterRetries(new TimeoutException()), "the connection timed out" },
        { AfterRetries(new AuthenticationException()), "the TLS handshake failed" },
        { ServerError(PostgresErrorCodes.InvalidPassword), "the server rejected the credentials" },
        { ServerError(PostgresErrorCodes.InvalidAuthorizationSpecification), "the server rejected the credentials" },
        { ServerError(PostgresErrorCodes.InvalidCatalogName), "the database does not exist" },
        { ServerError(PostgresErrorCodes.TooManyConnections), "the server has no free connections" },
        { AfterRetries(ServerError(PostgresErrorCodes.CannotConnectNow)), "the server is not accepting connections yet" },
        // Client-side Npgsql failures with no inner cause, e.g. TLS required but not offered by the server.
        { new NpgsqlException("SSL connection requested. No SSL enabled connection from this host is configured."), "the connection to the server failed" },
        { AfterRetries(new NpgsqlException("Exception while reading from stream")), "the connection to the server failed" },
    };

    [Theory]
    [MemberData(nameof(ConnectionFailures))]
    public void Describes_a_failure_to_reach_the_database(Exception exception, string expectedReason)
    {
        Assert.Equal(expectedReason, DatabaseConnectionFailure.Describe(exception));
    }

    public static TheoryData<Exception> OtherFailures => new()
    {
        // A migration with broken SQL: the server was reached and answered.
        ServerError(PostgresErrorCodes.SyntaxError),
        ServerError(PostgresErrorCodes.UndefinedTable),
        // A server error wrapping something that looks like a network cause is still a server error.
        new InvalidOperationException("wrapper", ServerError(PostgresErrorCodes.UniqueViolation)),
        new InvalidOperationException("a bug in a seeder"),
        new NullReferenceException(),
    };

    [Theory]
    [MemberData(nameof(OtherFailures))]
    public void Leaves_any_other_failure_alone(Exception exception)
    {
        Assert.Null(DatabaseConnectionFailure.Describe(exception));
    }
}
