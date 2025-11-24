using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MyHotix.Helpdesk.Domain.Interfaces;

namespace MyHotix.Helpdesk.Infrastructure.Services;

public class UnknownReclamationReconciler(
    IHelpdeskRepository helpdeskRepository,
    IConfiguration configuration,
    ILogger<UnknownReclamationReconciler> logger) : IUnknownReclamationReconciler
{
    private readonly IHelpdeskRepository _helpdeskRepository = helpdeskRepository;
    private readonly string _connectionString = configuration.GetConnectionString("HelpdeskConnection")
        ?? throw new InvalidOperationException("ConnectionString 'HelpdeskConnection' not found.");
    private readonly ILogger<UnknownReclamationReconciler> _logger = logger;

    public async Task<int> ReconcileAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Démarrage de la réconciliation des réclamations inconnues...");

        var reconciledCount = 0;

        // Récupérer les réclamations avec hôtel inconnu
        var unknownReclamations = await GetUnknownReclamationsAsync(cancellationToken);

        foreach (var reclamation in unknownReclamations)
        {
            if (string.IsNullOrWhiteSpace(reclamation.HotelReclamationFrom))
            {
                continue;
            }

            // Chercher un contact correspondant
            var contact = await _helpdeskRepository.FindContactByEmailAsync(
                reclamation.HotelReclamationFrom,
                cancellationToken);

            if (contact != null)
            {
                // Mettre à jour la réclamation
                await UpdateReclamationHotelAsync(
                    reclamation.HotelReclamationId,
                    contact.HotelId,
                    cancellationToken);

                reconciledCount++;
                _logger.LogInformation(
                    "Réclamation {ReclamationId} réconciliée avec l'hôtel {HotelId}.",
                    reclamation.HotelReclamationId,
                    contact.HotelId);
            }
        }

        _logger.LogInformation(
            "Réconciliation terminée. {Count} réclamation(s) réconciliée(s).",
            reconciledCount);

        return reconciledCount;
    }

    private async Task<List<UnknownReclamation>> GetUnknownReclamationsAsync(CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT hotel_reclamation_id, hotel_reclamation_from
            FROM hotel_reclamation
            WHERE hotel_id = 200082
                AND hotel_reclamation_from IS NOT NULL";

        var reclamations = new List<UnknownReclamation>();

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);

        await connection.OpenAsync(cancellationToken);
        using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            reclamations.Add(new UnknownReclamation
            {
                HotelReclamationId = reader.GetDecimal(0),
                HotelReclamationFrom = reader.GetString(1)
            });
        }

        return reclamations;
    }

    private async Task UpdateReclamationHotelAsync(
        decimal reclamationId,
        decimal hotelId,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            UPDATE hotel_reclamation
            SET hotel_id = @HotelId
            WHERE hotel_reclamation_id = @ReclamationId";

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);

        command.Parameters.AddWithValue("@HotelId", hotelId);
        command.Parameters.AddWithValue("@ReclamationId", reclamationId);

        await connection.OpenAsync(cancellationToken);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private class UnknownReclamation
    {
        public decimal HotelReclamationId { get; set; }
        public string HotelReclamationFrom { get; set; } = string.Empty;
    }
}
