namespace MyHotix.Helpdesk.Domain.Entities;

public class EmailData
{
    public int Id { get; set; }
    public string ExternalId { get; set; } = string.Empty;
    public string? Subject { get; set; }
    public string? Body { get; set; }
    public string? SenderEmail { get; set; }
    public string? SenderName { get; set; }
    public DateTimeOffset ReceivedDate { get; set; }
    public bool IsProcessed { get; set; }
    public DateTime? ProcessedDate { get; set; }
    public DateTime CreatedDate { get; set; }
}
