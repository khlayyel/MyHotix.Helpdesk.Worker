using System;
using MyHotix.Helpdesk.Domain.Models;

namespace MyHotix.Helpdesk.Domain.Interfaces;

    public interface IEmailService
    {
        Task<IReadOnlyCollection<EmailEnvelope>> GetEmailsAsync(DateTimeOffset sinceUtc, bool includeRead, CancellationToken cancellationToken);
        Task MarkAsProcessedAsync(string uniqueId, CancellationToken cancellationToken);
    }



