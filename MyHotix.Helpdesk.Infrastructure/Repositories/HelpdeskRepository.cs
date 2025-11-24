using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using MyHotix.Helpdesk.Domain.Constants;
using MyHotix.Helpdesk.Domain.Entities;
using MyHotix.Helpdesk.Domain.Interfaces;

namespace MyHotix.Helpdesk.Infrastructure.Repositories;

public class HelpdeskRepository : BaseRepository, IHelpdeskRepository
{
    public HelpdeskRepository(IConfiguration configuration) : base(configuration)
    {
    }

    public async Task<HotelContact?> FindContactByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT 
                hotel_contact_id, hotel_id, hotel_contact_nom, hotel_contact_prenom,
                hotel_contact_fonction, hotel_contact_tel, hotel_contact_email, hotel_contact_comment
            FROM hotel_contact 
            WHERE hotel_contact_email = @Email";

        using var connection = await CreateConnectionAsync(cancellationToken);
        using var command = new SqlCommand(sql, connection);
        AddParameter(command, "@Email", email);
        using var reader = await command.ExecuteReaderAsync(cancellationToken);

        if (await reader.ReadAsync(cancellationToken))
        {
            return MapHotelContact(reader);
        }

        return null;
    }

    public async Task<decimal> CreateReclamationAsync(HotelReclamation reclamation, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO hotel_reclamation (
                hotel_id, type_reclamation_id, origine_reclamation_id, etat_reclamation_id,
                hotel_reclamation_details, hotel_reclamation_comment,
                hotel_reclamation_from, hotel_reclamation_date, hotel_reclamation_date_creat,
                hotel_reclamation_heure_creat, hotel_reclamation_num_seq_year, hotel_reclamation_num_seq,
                email_source_id
            ) VALUES (
                @HotelId, @TypeReclamationId, @OrigineReclamationId, @EtatReclamationId,
                @HotelReclamationDetails, @HotelReclamationComment,
                @HotelReclamationFrom, @HotelReclamationDate, @HotelReclamationDateCreat,
                @HotelReclamationHeureCreat, @HotelReclamationNumSeqYear, @HotelReclamationNumSeq,
                @EmailSourceId
            );
            SELECT CAST(SCOPE_IDENTITY() AS DECIMAL(18,0));";

        using var connection = await CreateConnectionAsync(cancellationToken);
        using var command = new SqlCommand(sql, connection);

        AddParameter(command, "@HotelId", reclamation.HotelId);
        AddParameter(command, "@TypeReclamationId", reclamation.TypeReclamationId);
        AddParameter(command, "@OrigineReclamationId", reclamation.OrigineReclamationId);
        AddParameter(command, "@EtatReclamationId", reclamation.EtatReclamationId);
        AddParameter(command, "@HotelReclamationDetails", reclamation.HotelReclamationDetails);
        AddParameter(command, "@HotelReclamationComment", reclamation.HotelReclamationComment);
        AddParameter(command, "@HotelReclamationFrom", reclamation.HotelReclamationFrom);
        AddParameter(command, "@HotelReclamationDate", reclamation.HotelReclamationDate);
        AddParameter(command, "@HotelReclamationDateCreat", reclamation.HotelReclamationDateCreat);
        AddParameter(command, "@HotelReclamationHeureCreat", reclamation.HotelReclamationHeureCreat);
        AddParameter(command, "@HotelReclamationNumSeqYear", reclamation.HotelReclamationNumSeqYear);
        AddParameter(command, "@HotelReclamationNumSeq", reclamation.HotelReclamationNumSeq);
        AddParameter(command, "@EmailSourceId", reclamation.EmailSourceId);

        var id = (decimal)await command.ExecuteScalarAsync(cancellationToken);
        return id;
    }

    public async Task<int?> GetMaxSequenceNumberAsync(int year, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MAX(hotel_reclamation_num_seq) 
            FROM hotel_reclamation 
            WHERE hotel_reclamation_num_seq_year = @Year";

        using var connection = await CreateConnectionAsync(cancellationToken);
        using var command = new SqlCommand(sql, connection);
        AddParameter(command, "@Year", year);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result == DBNull.Value ? null : (int?)result;
    }

    public async Task<HotelContact?> FindOrCreateUnknownContactAsync(string email, string displayName, CancellationToken cancellationToken = default)
    {
        var existing = await FindContactByEmailAsync(email, cancellationToken);
        if (existing != null)
        {
            return existing;
        }

        var (nom, prenom) = ExtractNameParts(displayName, email);

        const string sql = @"
            INSERT INTO hotel_contact (
                hotel_id, hotel_contact_nom, hotel_contact_prenom, hotel_contact_email
            ) VALUES (
                @HotelId, @Nom, @Prenom, @Email
            );
            SELECT CAST(SCOPE_IDENTITY() AS DECIMAL(18,0));";

        using var connection = await CreateConnectionAsync(cancellationToken);
        using var command = new SqlCommand(sql, connection);

        AddParameter(command, "@HotelId", HelpdeskDefaults.UnknownHotelId);
        AddParameter(command, "@Nom", nom);
        AddParameter(command, "@Prenom", prenom);
        AddParameter(command, "@Email", email);

        var id = (decimal)await command.ExecuteScalarAsync(cancellationToken);
        return await FindContactByIdAsync(id, cancellationToken);
    }

    private async Task<HotelContact?> FindContactByIdAsync(decimal id, CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT 
                hotel_contact_id, hotel_id, hotel_contact_nom, hotel_contact_prenom,
                hotel_contact_fonction, hotel_contact_tel, hotel_contact_email, hotel_contact_comment
            FROM hotel_contact 
            WHERE hotel_contact_id = @Id";

        using var connection = await CreateConnectionAsync(cancellationToken);
        using var command = new SqlCommand(sql, connection);
        AddParameter(command, "@Id", id);
        using var reader = await command.ExecuteReaderAsync(cancellationToken);

        if (await reader.ReadAsync(cancellationToken))
        {
            return MapHotelContact(reader);
        }

        return null;
    }

    private static HotelContact MapHotelContact(SqlDataReader reader)
    {
        return new HotelContact
        {
            HotelContactId = reader.GetDecimal(reader.GetOrdinal("hotel_contact_id")),
            HotelId = reader.GetDecimal(reader.GetOrdinal("hotel_id")),
            HotelContactNom = GetNullableString(reader, "hotel_contact_nom"),
            HotelContactPrenom = GetNullableString(reader, "hotel_contact_prenom"),
            HotelContactFonction = GetNullableString(reader, "hotel_contact_fonction"),
            HotelContactTel = GetNullableString(reader, "hotel_contact_tel"),
            HotelContactEmail = GetNullableString(reader, "hotel_contact_email"),
            HotelContactComment = GetNullableString(reader, "hotel_contact_comment")
        };
    }

    private static (string? Nom, string? Prenom) ExtractNameParts(string? displayName, string email)
    {
        var source = displayName;
        if (string.IsNullOrWhiteSpace(source))
        {
            var localPart = email.Split('@')[0];
            source = localPart.Replace('.', ' ').Replace('_', ' ');
        }

        var parts = source
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToArray();

        if (parts.Length == 0)
        {
            return (null, null);
        }

        if (parts.Length == 1)
        {
            return (parts[0], null);
        }

        var nom = parts[^1];
        var prenom = string.Join(" ", parts[..^1]);

        return (nom, prenom);
    }
}
