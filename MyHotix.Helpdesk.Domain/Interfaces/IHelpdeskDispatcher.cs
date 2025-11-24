using MyHotix.Helpdesk.Domain.Entities;

namespace MyHotix.Helpdesk.Domain.Interfaces;

public interface IHelpdeskDispatcher
{
    Task DispatchAsync(EmailData emailData, CancellationToken cancellationToken);
}



