namespace BWOSToolbox.Models;

public sealed class LogEntry
{
    public DateTime Timestamp { get; init; } = DateTime.Now;
    public string Level { get; init; } = "Bilgi";
    public string Message { get; init; } = "";

    public string TimeText => Timestamp.ToString("HH:mm:ss");
}

