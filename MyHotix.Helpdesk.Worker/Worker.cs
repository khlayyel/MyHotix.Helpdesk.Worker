using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MyHotix.Helpdesk.Domain.Interfaces;
using MyHotix.Helpdesk.Worker.Options;

namespace MyHotix.Helpdesk.Worker;

public class EmailCollectorWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailCollectorWorker> _logger;
    private readonly TimeSpan _pollingInterval;
    private readonly int _dailyLookbackDays;
    private readonly bool _includeReadEmails;

    public EmailCollectorWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<WorkerSettings> workerOptions,
        ILogger<EmailCollectorWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        var settings = workerOptions.Value;
        var minutes = Math.Max(1, settings.PollingIntervalMinutes);
        _pollingInterval = TimeSpan.FromMinutes(minutes);
        _dailyLookbackDays = Math.Max(1, settings.DailyLookbackDays);
        _includeReadEmails = settings.IncludeReadEmails;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Worker Outlook démarré avec un intervalle de {Interval} minutes.", _pollingInterval.TotalMinutes);

        await ProcessEmailsAsync(stoppingToken);

        using var timer = new PeriodicTimer(_pollingInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ProcessEmailsAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Arrêt du worker demandé.");
        }
    }

    private async Task ProcessEmailsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
        var emailParser = scope.ServiceProvider.GetRequiredService<IEmailParser>();
        var emailRepository = scope.ServiceProvider.GetRequiredService<IEmailRepository>();

        try
        {
            var localStart = DateTime.Today;
            var localEnd = localStart.AddDays(1);
            var startOffset = new DateTimeOffset(localStart, TimeZoneInfo.Local.GetUtcOffset(localStart));
            var sinceUtc = startOffset.ToUniversalTime();
            var includeRead = _includeReadEmails;

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Synchronisation du jour (local) {Date}", localStart);
            }

            var emails = await emailService.GetEmailsAsync(sinceUtc, includeRead, cancellationToken);

            // Filtrer strictement sur la date système du jour (heure locale)
            emails = emails
                .Where(e =>
                {
                    var local = e.ReceivedDate.LocalDateTime;
                    return local >= localStart && local < localEnd;
                })
                .ToList();

            // Exclure les emails de réponse (sujet commençant par "Re:" ou "RE:")
            var originalCount = emails.Count;
            emails = emails
                .Where(e => !IsReplyEmail(e.Subject))
                .ToList();
            
            var excludedReplies = originalCount - emails.Count;
            if (excludedReplies > 0)
            {
                _logger.LogInformation("{Count} email(s) de réponse exclu(s) (sujet commence par Re: ou RE:).", excludedReplies);
            }

            if (emails.Count == 0)
            {
                _logger.LogInformation("Aucun email à traiter.");
                return;
            }

            foreach (var email in emails)
            {
                try
                {
                    var parsed = emailParser.Parse(email);
                    var inserted = await emailRepository.SaveAsync(parsed, cancellationToken);

                    if (!inserted)
                    {
                        _logger.LogInformation("Email {UniqueId} déjà connu, collecte ignorée.", email.UniqueId);
                        continue;
                    }

                    // NOTE: Don't mark as processed in DB here!
                    // ClaimDispatcherWorker will mark it as processed AFTER creating the reclamation
                    _logger.LogInformation("Email {UniqueId} enregistré et en attente de traitement.", email.UniqueId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors du traitement de l'email {UniqueId}", email.UniqueId);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur inattendue lors de la collecte des emails.");
        }
    }

    /// <summary>
    /// Vérifie si un email est une réponse (sujet commence par "Re:" ou "RE:")
    /// </summary>
    private static bool IsReplyEmail(string subject)
    {
        if (string.IsNullOrWhiteSpace(subject))
            return false;

        var trimmed = subject.Trim();
        return trimmed.StartsWith("Re:", StringComparison.OrdinalIgnoreCase) ||
               trimmed.StartsWith("RE:", StringComparison.Ordinal);
    }
}
