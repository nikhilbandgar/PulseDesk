namespace PulseDesk.Api.Options;

public class SlaMonitorOptions
{
    public const string SectionName = "SlaMonitor";

    public int CheckIntervalSeconds { get; set; } = 30;
    public int WarningMinutesBeforeDue { get; set; } = 30;
}