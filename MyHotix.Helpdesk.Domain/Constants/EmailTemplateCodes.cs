namespace MyHotix.Helpdesk.Domain.Constants;

/// <summary>
/// Codes des templates d'emails disponibles
/// </summary>
public static class EmailTemplateCodes
{
    /// <summary>
    /// Template envoyé lors de la réception d'une nouvelle réclamation
    /// </summary>
    public const string ReclamationReceived = "RECLAMATION_RECEIVED";
    
    /// <summary>
    /// Template envoyé lors de la résolution d'une réclamation
    /// </summary>
    public const string ReclamationResolved = "RECLAMATION_RESOLVED";
    
    /// <summary>
    /// Template envoyé lorsqu'une réclamation est en cours de traitement
    /// </summary>
    public const string ReclamationInProgress = "RECLAMATION_IN_PROGRESS";
    
    /// <summary>
    /// Template pour les réclamations nécessitant plus d'informations
    /// </summary>
    public const string ReclamationNeedMoreInfo = "RECLAMATION_NEED_MORE_INFO";
}

/// <summary>
/// Placeholders disponibles dans les templates
/// </summary>
public static class EmailPlaceholders
{
    public const string ReclamationId = "{ReclamationId}";
    public const string HotelName = "{HotelName}";
    public const string ContactName = "{ContactName}";
    public const string ReclamationDate = "{ReclamationDate}";
    public const string ReclamationTime = "{ReclamationTime}";
    public const string ReclamationDetails = "{ReclamationDetails}";
    public const string ReclamationComment = "{ReclamationComment}";
    public const string SequenceNumber = "{SequenceNumber}";
    public const string SequenceYear = "{SequenceYear}";
    public const string CurrentYear = "{CurrentYear}";
    public const string CurrentDate = "{CurrentDate}";
}
