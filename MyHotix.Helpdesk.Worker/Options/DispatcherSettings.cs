namespace MyHotix.Helpdesk.Worker.Options;

public class DispatcherSettings
{
    public int PollingIntervalSeconds { get; set; } = 30;
    public int MaxBatchSize { get; set; } = 50;
}


