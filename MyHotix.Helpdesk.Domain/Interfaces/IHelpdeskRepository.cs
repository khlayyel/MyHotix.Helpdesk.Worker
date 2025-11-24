using MyHotix.Helpdesk.Domain.Entities;

namespace MyHotix.Helpdesk.Domain.Interfaces;

/// <summary>
/// Repository interface for helpdesk operations
/// Follows Interface Segregation Principle
/// </summary>
public interface IHelpdeskRepository
{
    /// <summary>
    /// Finds a hotel contact by email address
    /// </summary>
    Task<HotelContact?> FindContactByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new reclamation and returns its ID
    /// </summary>
    Task<decimal> CreateReclamationAsync(HotelReclamation reclamation, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the maximum sequence number for a given year
    /// </summary>
    Task<int?> GetMaxSequenceNumberAsync(int year, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds or creates an unknown contact
    /// </summary>
    Task<HotelContact?> FindOrCreateUnknownContactAsync(string email, string displayName, CancellationToken cancellationToken = default);
}
