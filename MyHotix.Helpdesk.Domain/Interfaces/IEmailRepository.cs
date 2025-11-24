using MyHotix.Helpdesk.Domain.Entities;

namespace MyHotix.Helpdesk.Domain.Interfaces;

public interface IEmailRepository
{
    /// <summary>
    /// Enregistre l'email si l'identifiant (UID IMAP) n'existe pas encore.
    /// </summary>
    /// <returns>true si inséré, false sinon.</returns>
    Task<bool> SaveAsync(EmailData emailData, CancellationToken cancellationToken);

    Task MarkAsProcessedAsync(string id, CancellationToken cancellationToken);

Task<IReadOnlyCollection<EmailData>> GetUnprocessedAsync(int maxItems, CancellationToken cancellationToken);
}



