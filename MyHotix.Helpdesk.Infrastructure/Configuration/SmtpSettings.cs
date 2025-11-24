namespace MyHotix.Helpdesk.Infrastructure.Configuration;

/// <summary>
/// Configuration pour l'envoi d'emails SMTP
/// </summary>
public class SmtpSettings
{
    /// <summary>
    /// Hôte du serveur SMTP
    /// </summary>
    public string Host { get; set; } = string.Empty;
    
    /// <summary>
    /// Port du serveur SMTP (généralement 587 pour TLS, 465 pour SSL, 25 pour non sécurisé)
    /// </summary>
    public int Port { get; set; } = 587;
    
    /// <summary>
    /// Nom d'utilisateur pour l'authentification SMTP
    /// </summary>
    public string Username { get; set; } = string.Empty;
    
    /// <summary>
    /// Mot de passe pour l'authentification SMTP
    /// </summary>
    public string Password { get; set; } = string.Empty;
    
    /// <summary>
    /// Adresse email de l'expéditeur
    /// </summary>
    public string FromEmail { get; set; } = string.Empty;
    
    /// <summary>
    /// Nom de l'expéditeur
    /// </summary>
    public string FromName { get; set; } = "MyHotix Helpdesk";
    
    /// <summary>
    /// Utiliser SSL/TLS
    /// </summary>
    public bool UseSsl { get; set; } = true;
    
    /// <summary>
    /// Timeout en secondes
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;
    
    /// <summary>
    /// Ignorer la validation du certificat SSL (pour développement uniquement)
    /// </summary>
    public bool SkipCertificateValidation { get; set; } = false;
    
    /// <summary>
    /// Activer l'envoi d'emails (false pour désactiver en développement)
    /// </summary>
    public bool EnableEmailSending { get; set; } = true;
}
