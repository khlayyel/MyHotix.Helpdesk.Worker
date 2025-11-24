using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MyHotix.Helpdesk.Domain.Interfaces;
using MyHotix.Helpdesk.Worker.Options;

namespace MyHotix.Helpdesk.Worker;

public class ClaimDispatcherWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ClaimDispatcherWorker> _logger;
    private readonly TimeSpan _pollingInterval;
    private readonly int _batchSize;

    public ClaimDispatcherWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<DispatcherSettings> options,
        ILogger<ClaimDispatcherWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        var settings = options.Value;
        _pollingInterval = TimeSpan.FromSeconds(Math.Max(5, settings.PollingIntervalSeconds));
        _batchSize = Math.Max(1, settings.MaxBatchSize);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Worker de routage démarré (intervalle {Seconds}s).", _pollingInterval.TotalSeconds);

        await DispatchAsync(stoppingToken);

        using var timer = new PeriodicTimer(_pollingInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await DispatchAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Arrêt du worker de routage demandé.");
        }
    }

    private async Task DispatchAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var emailRepository = scope.ServiceProvider.GetRequiredService<IEmailRepository>();
        var helpdeskDispatcher = scope.ServiceProvider.GetRequiredService<IHelpdeskDispatcher>();
        var reconciler = scope.ServiceProvider.GetRequiredService<IUnknownReclamationReconciler>();

        try
        {
            var pending = await emailRepository.GetUnprocessedAsync(_batchSize, cancellationToken);

            if (pending.Count == 0)
            {
                _logger.LogInformation("Aucun email en attente de routage.");
            }
            else
            {
                foreach (var email in pending)
                {
                    if (email.ProcessedDate.HasValue)
                    {
                        await emailRepository.MarkAsProcessedAsync(email.ExternalId, cancellationToken);
                        _logger.LogInformation("Email {EmailId} déjà routé précédemment, marqué traité.", email.ExternalId);
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(email.SenderEmail) && email.SenderEmail.IndexOf("@hotixsoft.com", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        await emailRepository.MarkAsProcessedAsync(email.ExternalId, cancellationToken);
                        _logger.LogInformation("Email {EmailId} ignoré au routage (domaine hotixsoft.com).", email.ExternalId);
                        continue;
                    }

                    var dispatched = false;
                    try
                    {
                        await helpdeskDispatcher.DispatchAsync(email, cancellationToken);
                        dispatched = true;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Erreur lors du routage de l'email {EmailId}", email.ExternalId);
                    }
                    finally
                    {
                        try
                        {
                            await emailRepository.MarkAsProcessedAsync(email.ExternalId, cancellationToken);
                            if (dispatched)
                            {
                                _logger.LogInformation("Email {EmailId} routé et marqué traité.", email.ExternalId);
                            }
                            else
                            {
                                _logger.LogWarning("Email {EmailId} marqué traité malgré erreur de routage.", email.Id);
                            }
                        }
                        catch (Exception markEx)
                        {
                            _logger.LogError(markEx, "Impossible de marquer l'email {EmailId} comme traité.", email.Id);
                        }
                    }
                }
            }

            var reconciled = await reconciler.ReconcileAsync(cancellationToken);
            if (reconciled > 0)
            {
                _logger.LogInformation("{Count} réclamations inconnues réassignées après mise à jour des contacts.", reconciled);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur inattendue lors du routage des emails.");
        }
    }
}



