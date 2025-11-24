using Microsoft.Extensions.Logging;
using MyHotix.Helpdesk.Domain.Entities;
using MyHotix.Helpdesk.Domain.Interfaces;
using MyHotix.Helpdesk.Domain.Models;

namespace MyHotix.Helpdesk.Infrastructure.Services;

public class EmailParser(ILogger<EmailParser> logger) : IEmailParser
{
    private readonly ILogger<EmailParser> _logger = logger;

    public EmailData Parse(EmailEnvelope envelope)
    {
        try
        {
            var externalId = Normalize(envelope.UniqueId);
            if (string.IsNullOrEmpty(externalId))
            {
                externalId = Guid.NewGuid().ToString();
            }

            return new EmailData
            {
                ExternalId = externalId,
                Subject = Normalize(envelope.Subject),
                SenderEmail = ExtractEmail(envelope.Sender),
                SenderName = ExtractName(envelope.Sender),
                Body = Normalize(envelope.Body),
                ReceivedDate = envelope.ReceivedDate,
                ProcessedDate = null,
                IsProcessed = false,
                CreatedDate = DateTime.Now
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'analyse de l'email {EmailId}", envelope.UniqueId);
            throw;
        }
    }

    private static string Normalize(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        return input.Trim();
    }

    private static string? ExtractEmail(string sender)
    {
        if (string.IsNullOrWhiteSpace(sender))
        {
            return null;
        }

        // Format: "Name <email@domain.com>" ou "email@domain.com"
        var emailStart = sender.IndexOf('<');
        var emailEnd = sender.IndexOf('>');

        if (emailStart >= 0 && emailEnd > emailStart)
        {
            return sender.Substring(emailStart + 1, emailEnd - emailStart - 1).Trim();
        }

        return sender.Trim();
    }

    private static string? ExtractName(string sender)
    {
        if (string.IsNullOrWhiteSpace(sender))
        {
            return null;
        }

        // Format: "Name <email@domain.com>"
        var emailStart = sender.IndexOf('<');

        if (emailStart > 0)
        {
            return sender.Substring(0, emailStart).Trim().Trim('"');
        }

        return null;
    }
}
