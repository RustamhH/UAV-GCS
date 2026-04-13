namespace UAV.GCS.App.Models
{
    public class MissionLogEntry
    {
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string Message { get; set; } = string.Empty;
        public LogLevel Level { get; set; } = LogLevel.Info;

        public string FormattedTime => Timestamp.ToString("HH:mm:ss");
        public string LevelTag => Level switch
        {
            LogLevel.Warning => "[WARN]",
            LogLevel.Error   => "[ERR] ",
            LogLevel.Success => "[OK]  ",
            _                => "[INFO]"
        };
    }

    public enum LogLevel { Info, Warning, Error, Success }
}
