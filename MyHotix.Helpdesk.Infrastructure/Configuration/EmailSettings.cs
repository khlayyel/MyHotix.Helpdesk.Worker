namespace MyHotix.Helpdesk.Infrastructure.Configuration;

public class EmailSettings
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 993;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ProcessedFolder { get; set; } = "Processed";
    public int TimeoutSeconds { get; set; } = 120;
    public bool SkipCertificateValidation { get; set; } = false;
    public int MaxEmailsPerRun { get; set; } = 100;
}



