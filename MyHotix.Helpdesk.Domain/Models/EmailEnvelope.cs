namespace MyHotix.Helpdesk.Domain.Models;

public sealed record EmailEnvelope(
    string UniqueId,
    string Subject,
    string Sender,
    string Body,
    DateTimeOffset ReceivedDate);



