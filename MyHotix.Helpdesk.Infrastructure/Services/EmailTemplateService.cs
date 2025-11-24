using Microsoft.Extensions.Logging;
using MyHotix.Helpdesk.Domain.Constants;
using MyHotix.Helpdesk.Domain.Entities;
using MyHotix.Helpdesk.Domain.Interfaces;
using MyHotix.Helpdesk.Domain.Models;

namespace MyHotix.Helpdesk.Infrastructure.Services;

/// <summary>
/// Service simplifié qui charge les templates depuis des fichiers
/// </summary>
public class EmailTemplateService(ILogger<EmailTemplateService> logger) : IEmailTemplateService
{
    private readonly ILogger<EmailTemplateService> _logger = logger;
    private readonly string _templatesPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "EmailTemplates");

    public Task<EmailTemplate?> GetTemplateByCodeAsync(string templateCode, CancellationToken cancellationToken = default)
    {
        try
        {
            var htmlPath = Path.Combine(_templatesPath, $"{templateCode}.html");
            var txtPath = Path.Combine(_templatesPath, $"{templateCode}.txt");

            if (!File.Exists(htmlPath))
            {
                _logger.LogWarning("Template HTML {TemplateCode} introuvable à {Path}", templateCode, htmlPath);
                return Task.FromResult<EmailTemplate?>(null);
            }

            var htmlContent = File.ReadAllText(htmlPath);
            var txtContent = File.Exists(txtPath) ? File.ReadAllText(txtPath) : null;

            var template = new EmailTemplate
            {
                TemplateCode = templateCode,
                TemplateName = GetTemplateNameFromCode(templateCode),
                Subject = GetSubjectFromCode(templateCode),
                BodyHtml = htmlContent,
                BodyText = txtContent,
                IsActive = true
            };

            return Task.FromResult<EmailTemplate?>(template);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du chargement du template {TemplateCode}", templateCode);
            return Task.FromResult<EmailTemplate?>(null);
        }
    }

    public EmailResponse GenerateEmailFromTemplate(EmailTemplate template, TemplateData data, string recipientEmail)
    {
        try
        {
            var subject = ReplacePlaceholders(template.Subject, data);
            var bodyHtml = ReplacePlaceholders(template.BodyHtml, data);
            var bodyText = string.IsNullOrEmpty(template.BodyText) 
                ? null 
                : ReplacePlaceholders(template.BodyText, data);

            return new EmailResponse
            {
                To = recipientEmail,
                Subject = subject,
                BodyHtml = bodyHtml,
                BodyText = bodyText
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la génération de l'email depuis le template {TemplateCode}", template.TemplateCode);
            throw;
        }
    }

    private string ReplacePlaceholders(string content, TemplateData data)
    {
        if (string.IsNullOrEmpty(content))
            return content;

        var result = content;

        // Remplacer les placeholders standards
        result = result.Replace(EmailPlaceholders.ReclamationId, data.ReclamationId.ToString());
        result = result.Replace(EmailPlaceholders.HotelName, data.HotelName ?? "N/A");
        result = result.Replace(EmailPlaceholders.ContactName, data.ContactName ?? "Cher client");
        result = result.Replace(EmailPlaceholders.ReclamationDate, data.ReclamationDate.ToString("dd/MM/yyyy"));
        result = result.Replace(EmailPlaceholders.ReclamationTime, data.ReclamationDate.ToString("HH:mm"));
        result = result.Replace(EmailPlaceholders.ReclamationDetails, data.ReclamationDetails ?? "");
        result = result.Replace(EmailPlaceholders.ReclamationComment, data.ReclamationComment ?? "");
        result = result.Replace(EmailPlaceholders.SequenceNumber, data.SequenceNumber?.ToString() ?? "");
        result = result.Replace(EmailPlaceholders.SequenceYear, data.SequenceYear?.ToString() ?? "");
        result = result.Replace(EmailPlaceholders.CurrentYear, DateTime.Now.Year.ToString());
        result = result.Replace(EmailPlaceholders.CurrentDate, DateTime.Now.ToString("dd/MM/yyyy"));

        // Remplacer les propriétés personnalisées
        foreach (var kvp in data.CustomProperties)
        {
            result = result.Replace($"{{{kvp.Key}}}", kvp.Value);
        }

        return result;
    }

    private string GetTemplateNameFromCode(string code)
    {
        return code switch
        {
            EmailTemplateCodes.ReclamationReceived => "Confirmation de réclamation",
            EmailTemplateCodes.ReclamationResolved => "Réclamation résolue",
            EmailTemplateCodes.ReclamationInProgress => "Réclamation en cours",
            _ => "Email automatique"
        };
    }

    private string GetSubjectFromCode(string code)
    {
        return code switch
        {
            EmailTemplateCodes.ReclamationReceived => "✓ Réclamation #{ReclamationId} enregistrée - MyHotix Helpdesk",
            EmailTemplateCodes.ReclamationResolved => "✓ Réclamation #{ReclamationId} résolue - MyHotix Helpdesk",
            EmailTemplateCodes.ReclamationInProgress => "⏳ Réclamation #{ReclamationId} en cours - MyHotix Helpdesk",
            _ => "MyHotix Helpdesk - Réclamation #{ReclamationId}"
        };
    }
}
