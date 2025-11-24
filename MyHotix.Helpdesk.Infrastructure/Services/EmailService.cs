using System;
using System.Linq;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MyHotix.Helpdesk.Domain.Interfaces;
using MyHotix.Helpdesk.Domain.Models;
using MyHotix.Helpdesk.Infrastructure.Configuration;

namespace MyHotix.Helpdesk.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailSettings> options, ILogger<EmailService> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<EmailEnvelope>> GetEmailsAsync(DateTimeOffset sinceUtc, bool includeRead, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(async client =>
        {
            var inbox = client.Inbox;
            await inbox.OpenAsync(FolderAccess.ReadWrite, cancellationToken);

            var since = sinceUtc.UtcDateTime;

            SearchQuery query = SearchQuery.DeliveredAfter(since);
            if (!includeRead)
            {
                query = query.And(SearchQuery.NotSeen);
            }
            query = query
                .And(SearchQuery.Not(SearchQuery.FromContains("@hotixsoft.com")))
                .And(SearchQuery.Not(SearchQuery.FromContains("hotixsoft.com")))
                .And(SearchQuery.Not(SearchQuery.HeaderContains("From", "hotixsoft.com")))
                .And(SearchQuery.Not(SearchQuery.HeaderContains("Sender", "hotixsoft.com")))
                .And(SearchQuery.Not(SearchQuery.HeaderContains("Reply-To", "hotixsoft.com")))
                .And(SearchQuery.Not(SearchQuery.HeaderContains("Return-Path", "hotixsoft.com")));

            var uids = await inbox.SearchAsync(query, cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("{Count} emails trouvés depuis {Since}.", uids.Count, sinceUtc);
            }

            var selectedUids = (_settings.MaxEmailsPerRun > 0 ? uids.Take(_settings.MaxEmailsPerRun) : uids).ToList();
            if (_settings.MaxEmailsPerRun > 0 && uids.Count > selectedUids.Count)
            {
                _logger.LogInformation("Traitement limité à {Limit} emails sur {Total}, les suivants seront traités au prochain cycle.", selectedUids.Count, uids.Count);
            }

            var result = new List<EmailEnvelope>(selectedUids.Count);

            // Fetch only envelopes first to filter senders reliably
            var summaries = await inbox.FetchAsync(selectedUids, MessageSummaryItems.Envelope | MessageSummaryItems.UniqueId, cancellationToken);

            foreach (var summary in summaries)
            {
                try
                {
                    bool IsDomain(string? email) => (email ?? string.Empty).ToLowerInvariant().Contains("@hotixsoft.com");

                    var isHotix = false;

                    var from = summary.Envelope?.From;
                    if (from != null)
                    {
                        foreach (var addr in from.Mailboxes)
                        {
                            if (IsDomain(addr.Address)) { isHotix = true; break; }
                        }
                    }

                    if (!isHotix)
                    {
                        var senderList = summary.Envelope?.Sender; // InternetAddressList
                        if (senderList != null)
                        {
                            foreach (var addr in senderList.Mailboxes)
                            {
                                if (IsDomain(addr.Address)) { isHotix = true; break; }
                            }
                        }
                    }

                    if (!isHotix)
                    {
                        var replyTo = summary.Envelope?.ReplyTo;
                        if (replyTo != null)
                        {
                            foreach (var addr in replyTo.Mailboxes)
                            {
                                if (IsDomain(addr.Address)) { isHotix = true; break; }
                            }
                        }
                    }

                    if (isHotix)
                    {
                        continue;
                    }

                    var message = await inbox.GetMessageAsync(summary.UniqueId, cancellationToken);
                    result.Add(new EmailEnvelope(
                        summary.UniqueId.Id.ToString(),
                        message.Subject ?? string.Empty,
                        message.From?.ToString() ?? string.Empty,
                        message.TextBody ?? message.HtmlBody ?? string.Empty,
                        message.Date));
                }
                catch (Exception messageEx)
                {
                    _logger.LogError(messageEx, "Impossible de télécharger le message {Uid}", summary?.UniqueId.Id);
                }
            }

            return result;
        }, cancellationToken);
    }

    public async Task MarkAsProcessedAsync(string uniqueId, CancellationToken cancellationToken)
    {
        if (!UniqueId.TryParse(uniqueId, out var uid))
        {
            _logger.LogWarning("Identifiant d'email invalide: {UniqueId}", uniqueId);
            return;
        }

        try
        {
            await ExecuteAsync(async client =>
            {
                var inbox = client.Inbox;
                
                // Ensure inbox is open in ReadWrite mode
                if (!inbox.IsOpen)
                {
                    await inbox.OpenAsync(FolderAccess.ReadWrite, cancellationToken);
                }
                else if (inbox.Access != FolderAccess.ReadWrite)
                {
                    await inbox.CloseAsync(false, cancellationToken);
                    await inbox.OpenAsync(FolderAccess.ReadWrite, cancellationToken);
                }

                if (!inbox.IsOpen || inbox.Access != FolderAccess.ReadWrite)
                {
                    _logger.LogWarning("Impossible d'ouvrir la boîte de réception en mode ReadWrite pour {UniqueId}.", uniqueId);
                    return;
                }

                try
                {
                    var processedFolder = await GetOrCreateProcessedFolderAsync(client, cancellationToken);
                    await inbox.MoveToAsync(uid, processedFolder, cancellationToken);
                    _logger.LogInformation("Email {UniqueId} déplacé vers le dossier Processed.", uniqueId);
                }
                catch (Exception moveEx)
                {
                    _logger.LogWarning(moveEx, "Déplacement impossible pour {UniqueId}, tentative de marquage comme lu.", uniqueId);
                    
                    try
                    {
                        await inbox.AddFlagsAsync(uid, MessageFlags.Seen, true, cancellationToken);
                        _logger.LogInformation("Email {UniqueId} marqué comme lu.", uniqueId);
                    }
                    catch (Exception flagEx)
                    {
                        _logger.LogError(flagEx, "Impossible de marquer l'email {UniqueId} comme lu.", uniqueId);
                    }
                }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement de l'email {UniqueId}.", uniqueId);
        }
    }

    private async Task<T> ExecuteAsync<T>(Func<ImapClient, Task<T>> action, CancellationToken cancellationToken)
    {
        using var client = new ImapClient
        {
            Timeout = (int)TimeSpan.FromSeconds(Math.Max(30, _settings.TimeoutSeconds)).TotalMilliseconds
        };

        if (_settings.SkipCertificateValidation)
        {
            client.ServerCertificateValidationCallback = (_, _, _, _) => true;
            client.CheckCertificateRevocation = false;
        }

        try
        {
            await client.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.SslOnConnect, cancellationToken);
            await client.AuthenticateAsync(_settings.Username, _settings.Password, cancellationToken);
            var result = await action(client);
            await client.DisconnectAsync(true, cancellationToken);
            return result;
        }
        catch (AuthenticationException authEx)
        {
            _logger.LogError(authEx, "Authentification IMAP échouée.");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur IMAP lors de l'exécution d'une action.");
            throw;
        }
    }

    private async Task ExecuteAsync(Func<ImapClient, Task> action, CancellationToken cancellationToken)
    {
        await ExecuteAsync<object>(async client =>
        {
            await action(client);
            return null!;
        }, cancellationToken);
    }

    private async Task<IMailFolder> GetOrCreateProcessedFolderAsync(ImapClient client, CancellationToken cancellationToken)
    {
        var personal = client.GetFolder(client.PersonalNamespaces[0]);
        var existing = await personal.GetSubfoldersAsync(false, cancellationToken);
        var folder = existing.FirstOrDefault(f => string.Equals(f.Name, _settings.ProcessedFolder, StringComparison.OrdinalIgnoreCase));

        if (folder != null)
        {
            // Only open if not already open
            if (!folder.IsOpen)
            {
                await folder.OpenAsync(FolderAccess.ReadWrite, cancellationToken);
            }
            else if (folder.Access != FolderAccess.ReadWrite)
            {
                // If open but not in ReadWrite mode, close and reopen
                await folder.CloseAsync(false, cancellationToken);
                await folder.OpenAsync(FolderAccess.ReadWrite, cancellationToken);
            }
            return folder;
        }

        var created = await personal.CreateAsync(_settings.ProcessedFolder, true, cancellationToken);
        await created.OpenAsync(FolderAccess.ReadWrite, cancellationToken);
        return created;
    }

}



