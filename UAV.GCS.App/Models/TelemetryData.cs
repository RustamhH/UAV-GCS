namespace UAV.GCS.App.Models
{
    public class TelemetryData
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double Altitude { get; set; }
        public double Speed { get; set; }
        public double Heading { get; set; }
        public double BatteryLevel { get; set; }
        public string FlightMode { get; set; } = "MANUAL";
        public bool IsArmed { get; set; }
        public string Status { get; set; } = "IDLE";
        public List<DetectedTarget> DetectedTargets { get; set; } = new();
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    public class DetectedTarget
    {
        public string Label { get; set; } = string.Empty;
        public double Confidence { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
    }
}
