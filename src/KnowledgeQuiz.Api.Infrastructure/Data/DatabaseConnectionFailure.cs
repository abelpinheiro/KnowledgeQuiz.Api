using System.Net.Sockets;
using System.Security.Authentication;
using Npgsql;

namespace KnowledgeQuiz.Api.Infrastructure.Data;

/// <summary>
/// Tells a failure to reach the database apart from every other database failure.
/// </summary>
public static class DatabaseConnectionFailure
{
    /// <summary>
    /// Returns a short reason when the exception chain shows that the database could not be reached
    /// or refused the connection, or <c>null</c> for any other failure.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="PostgresException"/> derives from <see cref="NpgsqlException"/>: a migration with
    /// broken SQL also throws an <see cref="NpgsqlException"/>. Only the server errors that mean
    /// "you cannot use this database" count as connection failures; any other server error is a bug
    /// and must surface with its stack trace.
    /// </para>
    /// <para>
    /// A client-side <see cref="NpgsqlException"/> (one that is not a <see cref="PostgresException"/>)
    /// with no more specific cause, such as TLS required by the client but not offered by the server,
    /// is also a connection failure: Npgsql raises those while opening or using the connection.
    /// </para>
    /// <para>
    /// The reason is fixed text. It never quotes an exception message, which can contain the host,
    /// the user name or text sent by the server.
    /// </para>
    /// </remarks>
    public static string? Describe(Exception exception)
    {
        var sawClientError = false;
        for (var current = exception; current is not null; current = current.InnerException)
        {
            switch (current)
            {
                case PostgresException postgres:
                    return DescribeServerError(postgres.SqlState);
                case SocketException { SocketErrorCode: SocketError.HostNotFound or SocketError.TryAgain or SocketError.NoData }:
                    return "the host name could not be resolved";
                case SocketException:
                    return "the server could not be reached";
                case TimeoutException:
                    return "the connection timed out";
                case AuthenticationException:
                    return "the TLS handshake failed";
                case NpgsqlException:
                    sawClientError = true;
                    break;
            }
        }

        return sawClientError ? "the connection to the server failed" : null;
    }

    private static string? DescribeServerError(string sqlState) => sqlState switch
    {
        _ when sqlState.StartsWith("28", StringComparison.Ordinal) => "the server rejected the credentials",
        PostgresErrorCodes.InvalidCatalogName => "the database does not exist",
        PostgresErrorCodes.TooManyConnections => "the server has no free connections",
        PostgresErrorCodes.CannotConnectNow => "the server is not accepting connections yet",
        _ => null
    };
}
