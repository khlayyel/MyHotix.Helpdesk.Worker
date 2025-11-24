using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace MyHotix.Helpdesk.Infrastructure.Repositories;

/// <summary>
/// Base repository class providing common database operations
/// Follows DRY principle by centralizing connection management
/// </summary>
public abstract class BaseRepository
{
    protected readonly string ConnectionString;

    protected BaseRepository(IConfiguration configuration)
    {
        ConnectionString = configuration.GetConnectionString("HelpdeskConnection")
            ?? throw new InvalidOperationException("ConnectionString 'HelpdeskConnection' not found.");
    }

    /// <summary>
    /// Creates and opens a SQL connection
    /// </summary>
    protected async Task<SqlConnection> CreateConnectionAsync(CancellationToken cancellationToken = default)
    {
        var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    /// <summary>
    /// Safely gets a nullable string from SqlDataReader
    /// </summary>
    protected static string? GetNullableString(SqlDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    /// <summary>
    /// Safely gets a nullable decimal from SqlDataReader
    /// </summary>
    protected static decimal? GetNullableDecimal(SqlDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);
        return reader.IsDBNull(ordinal) ? null : reader.GetDecimal(ordinal);
    }

    /// <summary>
    /// Safely gets a nullable DateTime from SqlDataReader
    /// </summary>
    protected static DateTime? GetNullableDateTime(SqlDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);
        return reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);
    }

    /// <summary>
    /// Safely gets a nullable int from SqlDataReader
    /// </summary>
    protected static int? GetNullableInt(SqlDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);
        return reader.IsDBNull(ordinal) ? null : reader.GetInt32(ordinal);
    }

    /// <summary>
    /// Adds a parameter to SqlCommand, handling null values
    /// </summary>
    protected static void AddParameter(SqlCommand command, string parameterName, object? value)
    {
        command.Parameters.AddWithValue(parameterName, value ?? DBNull.Value);
    }
}
