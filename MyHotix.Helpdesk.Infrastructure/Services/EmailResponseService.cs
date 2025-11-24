using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using MyHotix.Helpdesk.Domain.Interfaces;
using MyHotix.Helpdesk.Domain.Models;
using MyHotix.Helpdesk.Infrastructure.Configuration;

namespace MyHotix.Helpdesk.Infrastructure.Services;

public class EmailResponseService(
    IEmailTemplateService templateService,
    IOptions<SmtpSettings> smtpOptions,
    ILogger<EmailResponseService> logger) : IEmailResponseService
{
    private readonly IEmailTemplateService _templateService = templateService;
    private readonly SmtpSettings _smtpSettings = smtpOptions.Value;
    private readonly ILogger<EmailResponseService> _logger = logger;

    public async Task<bool> SendEmailAsync(EmailResponse email, CancellationToken cancellationToken = default)
    {
        if (!_smtpSettings.EnableEmailSending)
        {
            _logger.LogInformation("Envoi d'email désactivé. Email vers {To} non envoyé (Sujet: {Subject})", 
                email.To, email.Subject);
            return true; // Simuler le succès en mode désactivé
        }

        try
        {
            var message = CreateMimeMessage(email);

            using var client = new SmtpClient
            {
                Timeout = (int)TimeSpan.FromSeconds(_smtpSettings.TimeoutSeconds).TotalMilliseconds
            };

            if (_smtpSettings.SkipCertificateValidation)
            {
                client.ServerCertificateValidationCallback = (_, _, _, _) => true;
                client.CheckCertificateRevocation = false;
            }

            // Port 465 uses SSL (SslOnConnect), Port 587 uses StartTls
            var secureSocketOptions = _smtpSettings.Port == 465 
                ? SecureSocketOptions.SslOnConnect 
                : (_smtpSettings.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None);

            await client.ConnectAsync(
                _smtpSettings.Host, 
                _smtpSettings.Port, 
                secureSocketOptions, 
                cancellationToken);

            if (!string.IsNullOrEmpty(_smtpSettings.Username) && !string.IsNullOrEmpty(_smtpSettings.Password))
            {
                await client.AuthenticateAsync(_smtpSettings.Username, _smtpSettings.Password, cancellationToken);
            }

            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation("Email envoyé avec succès à {To} (Sujet: {Subject})", email.To, email.Subject);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'envoi de l'email à {To}", email.To);
            return false;
        }
    }

    public async Task<bool> SendReclamationResponseAsync(
        string templateCode, 
        TemplateData templateData, 
        string recipientEmail,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Récupérer le template
            var template = await _templateService.GetTemplateByCodeAsync(templateCode, cancellationToken);
            
            if (template == null)
            {
                _logger.LogWarning("Template {TemplateCode} introuvable, email non envoyé pour la réclamation {ReclamationId}", 
                    templateCode, templateData.ReclamationId);
                return false;
            }

            // Générer l'email depuis le template
            var emailResponse = _templateService.GenerateEmailFromTemplate(template, templateData, recipientEmail);

            // Envoyer l'email
            return await SendEmailAsync(emailResponse, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'envoi de la réponse pour la réclamation {ReclamationId}", 
                templateData.ReclamationId);
            return false;
        }
    }

    private MimeMessage CreateMimeMessage(EmailResponse email)
    {
        var message = new MimeMessage();
        
        // From
        message.From.Add(new MailboxAddress(_smtpSettings.FromName, _smtpSettings.FromEmail));
        
        // To
        message.To.Add(MailboxAddress.Parse(email.To));
        
        // Cc
        foreach (var cc in email.Cc)
        {
            message.Cc.Add(MailboxAddress.Parse(cc));
        }
        
        // Bcc
        foreach (var bcc in email.Bcc)
        {
            message.Bcc.Add(MailboxAddress.Parse(bcc));
        }
        
        // Reply-To
        if (!string.IsNullOrEmpty(email.ReplyTo))
        {
            message.ReplyTo.Add(MailboxAddress.Parse(email.ReplyTo));
        }
        
        // Subject
        message.Subject = email.Subject;
        
        // Body
        var builder = new BodyBuilder();
        
        if (!string.IsNullOrEmpty(email.BodyHtml))
        {
            builder.HtmlBody = email.BodyHtml;
        }
        
        if (!string.IsNullOrEmpty(email.BodyText))
        {
            builder.TextBody = email.BodyText;
        }
        
        message.Body = builder.ToMessageBody();
        
        return message;
    }

    private string ExtractContactName(string? emailFrom)
    {
        if (string.IsNullOrWhiteSpace(emailFrom))
            return "Cher client";

        // Essayer d'extraire le nom depuis l'email
        var parts = emailFrom.Split('@');
        if (parts.Length > 0)
        {
            var localPart = parts[0].Replace('.', ' ').Replace('_', ' ');
            return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(localPart.ToLower());
        }

        return "Cher client";
    }
}
