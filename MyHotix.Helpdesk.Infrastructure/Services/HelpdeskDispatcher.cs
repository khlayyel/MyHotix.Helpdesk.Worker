using Microsoft.Extensions.Logging;
using MimeKit;
using MyHotix.Helpdesk.Domain.Constants;
using MyHotix.Helpdesk.Domain.Entities;
using MyHotix.Helpdesk.Domain.Interfaces;

namespace MyHotix.Helpdesk.Infrastructure.Services;

public class HelpdeskDispatcher(
    IHelpdeskRepository helpdeskRepository,
    IEmailResponseService emailResponseService,
    ILogger<HelpdeskDispatcher> logger) : IHelpdeskDispatcher
{
    private readonly IHelpdeskRepository _helpdeskRepository = helpdeskRepository;
    private readonly IEmailResponseService _emailResponseService = emailResponseService;
    private readonly ILogger<HelpdeskDispatcher> _logger = logger;

    public async Task DispatchAsync(EmailData emailData, CancellationToken cancellationToken)
    {
        _logger.LogDebug("DispatchAsync started for email {ExternalId}", emailData.ExternalId);
        
        var senderInfo = ExtractSenderInfo(emailData);

        if (string.IsNullOrWhiteSpace(senderInfo.Email))
        {
            _logger.LogWarning("Email {ExternalId} sans adresse expéditeur valide, ignoré.", emailData.Id);
            return;
        }

        _logger.LogDebug("Sender email: {Email}, searching for contact...", senderInfo.Email);
        
        // Chercher le contact
        var contact = await FindContactAsync(senderInfo.Email, cancellationToken);

        if (contact != null)
        {
            _logger.LogDebug("Contact found: {ContactId}, creating known reclamation...", contact.HotelContactId);
            await CreateKnownReclamationAsync(emailData, contact, senderInfo, cancellationToken);
        }
        else
        {
            _logger.LogDebug("Contact not found, creating unknown reclamation...");
            await CreateUnknownReclamationAsync(emailData, senderInfo, cancellationToken);
        }
        
        _logger.LogDebug("DispatchAsync completed for email {ExternalId}", emailData.ExternalId);
    }

    private async Task<HotelContact?> FindContactAsync(string email, CancellationToken cancellationToken)
    {
        return await _helpdeskRepository.FindContactByEmailAsync(email, cancellationToken);
    }

    private async Task CreateKnownReclamationAsync(
        EmailData email,
        HotelContact contact,
        SenderInfo senderInfo,
        CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        var year = now.Year;
        var nextSequence = await GetNextSequenceAsync(year, cancellationToken);

        var reclamation = new HotelReclamation
        {
            HotelId = contact.HotelId,
            HotelReclamationDetails = Truncate(email.Body, 4000),
            HotelReclamationComment = Truncate(email.Subject, 500),
            HotelReclamationFrom = senderInfo.Email,
            HotelReclamationDate = email.ReceivedDate.DateTime,
            HotelReclamationDateCreat = now.Date,
            HotelReclamationHeureCreat = now,
            HotelReclamationNumSeqYear = year,
            HotelReclamationNumSeq = nextSequence,
            EmailSourceId = email.ExternalId
        };

        var reclamationId = await _helpdeskRepository.CreateReclamationAsync(reclamation, cancellationToken);
        reclamation.HotelReclamationId = reclamationId;

        _logger.LogInformation("Réclamation créée pour l'hôtel {HotelId} depuis l'email {ExternalId}.", contact.HotelId, email.Id);
        
        // Envoyer un email de confirmation automatique
        // MODE TEST: Envoyer uniquement à khalilouerghemmi@gmail.com et nabdelli.na@gmail.com
        var testEmails = new[] { "khalilouerghemmi@gmail.com", "nabdelli.na@gmail.com" };
        
        if (testEmails.Any(e => e.Equals(senderInfo.Email, StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var templateData = new MyHotix.Helpdesk.Domain.Models.TemplateData
                {
                    ReclamationId = (int)reclamation.HotelReclamationId,
                    ContactName = ExtractContactName(senderInfo, contact),
                    ReclamationDate = reclamation.HotelReclamationDate ?? DateTime.Now,
                    ReclamationDetails = reclamation.HotelReclamationDetails,
                    ReclamationComment = reclamation.HotelReclamationComment,
                    SequenceNumber = reclamation.HotelReclamationNumSeq ?? 0,
                    SequenceYear = reclamation.HotelReclamationNumSeqYear ?? year
                };
                
                await _emailResponseService.SendReclamationResponseAsync(
                    EmailTemplateCodes.ReclamationReceived,
                    templateData,
                    senderInfo.Email,
                    cancellationToken);
                    
                _logger.LogInformation("Email de confirmation envoyé à {Email} pour la réclamation {ReclamationId}.", 
                    senderInfo.Email, reclamation.HotelReclamationId);
            }
            catch (Exception emailEx)
            {
                _logger.LogWarning(emailEx, "Impossible d'envoyer l'email de confirmation pour la réclamation {ReclamationId}.", 
                    reclamation.HotelReclamationId);
                // Ne pas bloquer le processus si l'envoi d'email échoue
            }
        }
        else
        {
            _logger.LogInformation("MODE TEST: Email de confirmation désactivé pour {Email} (uniquement emails de test autorisés).", 
                senderInfo.Email);
        }
    }

    private async Task CreateUnknownReclamationAsync(EmailData email, SenderInfo senderInfo, CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        var year = now.Year;
        var nextSequence = await GetNextSequenceAsync(year, cancellationToken);

        // Créer ou récupérer le contact "inconnu"
        await EnsureUnknownContactExistsAsync(senderInfo, cancellationToken);

        var reclamation = new HotelReclamation
        {
            HotelId = HelpdeskDefaults.UnknownHotelId, // 200082 - Hôtel "Non identifié"
            HotelReclamationDetails = Truncate(email.Body, 4000),
            HotelReclamationComment = Truncate(email.Subject, 500),
            HotelReclamationFrom = senderInfo.Email,
            HotelReclamationDate = email.ReceivedDate.DateTime,
            HotelReclamationDateCreat = now.Date,
            HotelReclamationHeureCreat = now,
            HotelReclamationNumSeqYear = year,
            HotelReclamationNumSeq = nextSequence,
            EmailSourceId = email.ExternalId
        };


        var reclamationId = await _helpdeskRepository.CreateReclamationAsync(reclamation, cancellationToken);
        reclamation.HotelReclamationId = reclamationId;

        _logger.LogInformation("Réclamation créée (hôtel par défaut 0000) depuis l'email {ExternalId}.", email.Id);
        
        // Envoyer un email de confirmation automatique même pour les contacts inconnus
        // MODE TEST: Envoyer uniquement à khalilouerghemmi@gmail.com et nabdelli.na@gmail.com
        var testEmails = new[] { "khalilouerghemmi@gmail.com", "nabdelli.na@gmail.com" };
        
        if (testEmails.Any(e => e.Equals(senderInfo.Email, StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var templateData = new MyHotix.Helpdesk.Domain.Models.TemplateData
                {
                    ReclamationId = (int)reclamation.HotelReclamationId,
                    ContactName = ExtractContactName(senderInfo, null),
                    ReclamationDate = reclamation.HotelReclamationDate ?? DateTime.Now,
                    ReclamationDetails = reclamation.HotelReclamationDetails,
                    ReclamationComment = reclamation.HotelReclamationComment,
                    SequenceNumber = reclamation.HotelReclamationNumSeq ?? 0,
                    SequenceYear = reclamation.HotelReclamationNumSeqYear ?? year
                };
                
                await _emailResponseService.SendReclamationResponseAsync(
                    EmailTemplateCodes.ReclamationReceived,
                    templateData,
                    senderInfo.Email,
                    cancellationToken);
                    
                _logger.LogInformation("Email de confirmation envoyé à {Email} pour la réclamation inconnue {ReclamationId}.", 
                    senderInfo.Email, reclamation.HotelReclamationId);
            }
            catch (Exception emailEx)
            {
                _logger.LogWarning(emailEx, "Impossible d'envoyer l'email de confirmation pour la réclamation inconnue {ReclamationId}.", 
                    reclamation.HotelReclamationId);
                // Ne pas bloquer le processus si l'envoi d'email échoue
            }
        }
        else
        {
            _logger.LogInformation("MODE TEST: Email de confirmation désactivé pour {Email} (uniquement emails de test autorisés).", 
                senderInfo.Email);
        }
    }

    private async Task EnsureUnknownContactExistsAsync(SenderInfo senderInfo, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(senderInfo.Email))
        {
            return;
        }

        await _helpdeskRepository.FindOrCreateUnknownContactAsync(
            senderInfo.Email,
            senderInfo.DisplayName,
            cancellationToken);
    }

    private SenderInfo ExtractSenderInfo(EmailData emailData)
    {
        var senderEmail = emailData.SenderEmail?.Trim().ToLowerInvariant();
        var senderName = emailData.SenderName?.Trim();

        if (string.IsNullOrWhiteSpace(senderEmail))
        {
            return SenderInfo.Empty;
        }

        return new SenderInfo(senderEmail, senderName ?? string.Empty);
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }

    private async Task<int> GetNextSequenceAsync(int year, CancellationToken cancellationToken)
    {
        var currentMax = await _helpdeskRepository.GetMaxSequenceNumberAsync(year, cancellationToken);
        return (currentMax ?? 0) + 1;
    }

    private static string ExtractContactName(SenderInfo senderInfo, HotelContact? contact)
    {
        // Utiliser le contact si disponible
        if (contact != null)
        {
            var fullName = $"{contact.HotelContactPrenom} {contact.HotelContactNom}".Trim();
            if (!string.IsNullOrWhiteSpace(fullName))
            {
                return fullName;
            }
        }

        // Sinon utiliser le DisplayName
        if (!string.IsNullOrWhiteSpace(senderInfo.DisplayName))
        {
            return senderInfo.DisplayName.Trim();
        }

        if (string.IsNullOrWhiteSpace(senderInfo.Email))
        {
            return "Cher client";
        }

        // Extraire le nom depuis l'email
        var parts = senderInfo.Email.Split('@');
        if (parts.Length > 0)
        {
            var localPart = parts[0].Replace('.', ' ').Replace('_', ' ');
            return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(localPart.ToLower());
        }

        return "Cher client";
    }

    private readonly record struct SenderInfo(string Email, string DisplayName)
    {
        public static SenderInfo Empty => new(string.Empty, string.Empty);
    }
}
