namespace MyHotix.Helpdesk.Domain.Models;

/// <summary>
/// Modèle simple pour un template d'email chargé depuis un fichier
/// </summary>
public class EmailTemplate
{
    public string TemplateCode { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string BodyHtml { get; set; } = string.Empty;
    public string? BodyText { get; set; }
    public bool IsActive { get; set; } = true;
}
