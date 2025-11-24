using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using MyHotix.Helpdesk.Domain.Entities;
using MyHotix.Helpdesk.Domain.Interfaces;

namespace MyHotix.Helpdesk.Infrastructure.Repositories;

/// <summary>
/// Repository for email data operations
/// Optimized following SOLID principles
/// </summary>
public class EmailRepository : BaseRepository, IEmailRepository
{
    public EmailRepository(IConfiguration configuration) : base(configuration)
    {
    }

    public async Task<bool> SaveAsync(EmailData email, CancellationToken cancellationToken)
    {
        // Vérifier si l'email existe déjà
        if (await EmailExistsAsync(email.ExternalId, cancellationToken))
        {
            return false;
        }

        const string sql = @"
            INSERT INTO EmailData (
                ExternalId, Subject, Body, SenderEmail, SenderName, 
                ReceivedDate, IsProcessed, ProcessedDate, CreatedDate
            ) VALUES (
                @ExternalId, @Subject, @Body, @SenderEmail, @SenderName,
                @ReceivedDate, @IsProcessed, @ProcessedDate, @CreatedDate
            )";

        using var connection = await CreateConnectionAsync(cancellationToken);
        using var command = new SqlCommand(sql, connection);

        AddParameter(command, "@ExternalId", email.ExternalId);
        AddParameter(command, "@Subject", email.Subject);
        AddParameter(command, "@Body", email.Body);
        AddParameter(command, "@SenderEmail", email.SenderEmail);
        AddParameter(command, "@SenderName", email.SenderName);
        AddParameter(command, "@ReceivedDate", email.ReceivedDate);
        AddParameter(command, "@IsProcessed", email.IsProcessed);
        AddParameter(command, "@ProcessedDate", email.ProcessedDate);
        AddParameter(command, "@CreatedDate", email.CreatedDate);

        await command.ExecuteNonQueryAsync(cancellationToken);
        return true;
    }

    public async Task MarkAsProcessedAsync(string id, CancellationToken cancellationToken)
    {
        const string sql = @"
            UPDATE EmailData 
            SET IsProcessed = 1, ProcessedDate = @ProcessedDate 
            WHERE ExternalId = @ExternalId";

        using var connection = await CreateConnectionAsync(cancellationToken);
        using var command = new SqlCommand(sql, connection);

        AddParameter(command, "@ExternalId", id);
        AddParameter(command, "@ProcessedDate", DateTime.Now);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<EmailData>> GetUnprocessedAsync(int maxItems, CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT TOP (@MaxItems) 
                Id, ExternalId, Subject, Body, SenderEmail, SenderName,
                ReceivedDate, IsProcessed, ProcessedDate, CreatedDate
            FROM EmailData 
            WHERE IsProcessed = 0 
            ORDER BY ReceivedDate ASC";

        var emails = new List<EmailData>();

        using var connection = await CreateConnectionAsync(cancellationToken);
        using var command = new SqlCommand(sql, connection);

        command.Parameters.AddWithValue("@MaxItems", maxItems);

        using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            emails.Add(MapEmailData(reader));
        }

        return emails;
    }

    private async Task<bool> EmailExistsAsync(string externalId, CancellationToken cancellationToken)
    {
        const string sql = "SELECT COUNT(1) FROM EmailData WHERE ExternalId = @ExternalId";

        using var connection = await CreateConnectionAsync(cancellationToken);
        using var command = new SqlCommand(sql, connection);

        AddParameter(command, "@ExternalId", externalId);

        var count = (int)await command.ExecuteScalarAsync(cancellationToken);
        return count > 0;
    }

    private static EmailData MapEmailData(SqlDataReader reader)
    {
        return new EmailData
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            ExternalId = reader.GetString(reader.GetOrdinal("ExternalId")),
            Subject = GetNullableString(reader, "Subject"),
            Body = GetNullableString(reader, "Body"),
            SenderEmail = GetNullableString(reader, "SenderEmail"),
            SenderName = GetNullableString(reader, "SenderName"),
            ReceivedDate = reader.GetDateTimeOffset(reader.GetOrdinal("ReceivedDate")),
            IsProcessed = reader.GetBoolean(reader.GetOrdinal("IsProcessed")),
            ProcessedDate = GetNullableDateTime(reader, "ProcessedDate"),
            CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate"))
        };
    }
}
