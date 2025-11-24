namespace MyHotix.Helpdesk.Worker.Options;

public class WorkerSettings
{
    public int PollingIntervalMinutes { get; set; } = 5;
    public int DailyLookbackDays { get; set; } = 1;
    public bool IncludeReadEmails { get; set; } = true;
}



