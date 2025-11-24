namespace MyHotix.Helpdesk.Domain.Models;

/// <summary>
/// Modèle représentant un email de réponse à envoyer
/// </summary>
public class EmailResponse
{
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string BodyHtml { get; set; } = string.Empty;
    public string? BodyText { get; set; }
    public string? ReplyTo { get; set; }
    public List<string> Cc { get; set; } = new();
    public List<string> Bcc { get; set; } = new();
}

/// <summary>
/// Données pour remplir les placeholders du template
/// </summary>
public class TemplateData
{
    public decimal ReclamationId { get; set; }
    public string? HotelName { get; set; }
    public string? ContactName { get; set; }
    public DateTime ReclamationDate { get; set; }
    public string? ReclamationDetails { get; set; }
    public string? ReclamationComment { get; set; }
    public int? SequenceNumber { get; set; }
    public int? SequenceYear { get; set; }
    
    /// <summary>
    /// Propriétés personnalisées supplémentaires
    /// </summary>
    public Dictionary<string, string> CustomProperties { get; set; } = new();
}
