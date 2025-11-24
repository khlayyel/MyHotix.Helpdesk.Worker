using MyHotix.Helpdesk.Domain.Models;

namespace MyHotix.Helpdesk.Domain.Interfaces;

/// <summary>
/// Service pour gérer les templates d'emails
/// </summary>
public interface IEmailTemplateService
{
    /// <summary>
    /// Récupère un template par son code
    /// </summary>
    Task<EmailTemplate?> GetTemplateByCodeAsync(string templateCode, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Génère le contenu d'un email à partir d'un template et des données
    /// </summary>
    EmailResponse GenerateEmailFromTemplate(EmailTemplate template, TemplateData data, string recipientEmail);
}

/// <summary>
/// Service pour envoyer des emails de réponse
/// </summary>
public interface IEmailResponseService
{
    /// <summary>
    /// Envoie un email de réponse
    /// </summary>
    Task<bool> SendEmailAsync(EmailResponse email, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Envoie une réponse automatique pour une réclamation
    /// </summary>
    Task<bool> SendReclamationResponseAsync(
        string templateCode, 
        TemplateData templateData, 
        string recipientEmail,
        CancellationToken cancellationToken = default);
}
