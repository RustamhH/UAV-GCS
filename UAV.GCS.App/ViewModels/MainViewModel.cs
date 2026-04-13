using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using UAV.GCS.App.Commands;
using UAV.GCS.App.Models;
using UAV.GCS.App.Services;

namespace UAV.GCS.App.ViewModels
{
    public class MainViewModel : ViewModelBase, IDisposable
    {
        private readonly TelemetryService _telemetryService;

        private double _altitude;
        private double _speed;
        private double _heading;
        private double _batteryLevel;
        private double _latitude;
        private double _longitude;
        private string _flightMode = "MANUAL";
        private bool _isArmed;
        private string _uavStatus = "IDLE";

        private string _connectionStatus = "DISCONNECTED";
        private string _host = "127.0.0.1";
        private int _port = 5005;

        private ObservableCollection<DetectedTarget> _detectedTargets = new();

        private ObservableCollection<MissionLogEntry> _missionLog = new();

        public double Altitude        { get => _altitude;        set => SetProperty(ref _altitude, value); }
        public double Speed           { get => _speed;           set => SetProperty(ref _speed, value); }
        public double Heading         { get => _heading;         set => SetProperty(ref _heading, value); }
        public double BatteryLevel    { get => _batteryLevel;    set => SetProperty(ref _batteryLevel, value); }
        public double Latitude        { get => _latitude;        set => SetProperty(ref _latitude, value); }
        public double Longitude       { get => _longitude;       set => SetProperty(ref _longitude, value); }
        public string FlightMode      { get => _flightMode;      set => SetProperty(ref _flightMode, value); }
        public bool   IsArmed         { get => _isArmed;         set => SetProperty(ref _isArmed, value); }
        public string UavStatus       { get => _uavStatus;       set => SetProperty(ref _uavStatus, value); }
        public string ConnectionStatus{ get => _connectionStatus; set => SetProperty(ref _connectionStatus, value); }
        public string Host            { get => _host;            set => SetProperty(ref _host, value); }
        public int    Port            { get => _port;            set => SetProperty(ref _port, value); }

        public ObservableCollection<DetectedTarget> DetectedTargets
        {
            get => _detectedTargets;
            set => SetProperty(ref _detectedTargets, value);
        }

        public ObservableCollection<MissionLogEntry> MissionLog
        {
            get => _missionLog;
            set => SetProperty(ref _missionLog, value);
        }

        public string ArmLabel => IsArmed ? "DISARM" : "ARM";
        public bool IsConnected => ConnectionStatus == "CONNECTED";

        public ICommand ConnectCommand    { get; }
        public ICommand DisconnectCommand { get; }
        public ICommand ArmToggleCommand  { get; }
        public ICommand SetModeAutoCommand{ get; }
        public ICommand SetModeManualCommand{ get; }
        public ICommand ReturnToHomeCommand { get; }
        public ICommand EmergencyStopCommand{ get; }

        public MainViewModel()
        {
            _telemetryService = new TelemetryService();
            _telemetryService.TelemetryReceived       += OnTelemetryReceived;
            _telemetryService.ConnectionStatusChanged += OnConnectionStatusChanged;

            ConnectCommand     = new RelayCommand(async () => await ConnectAsync(), () => !IsConnected);
            DisconnectCommand  = new RelayCommand(Disconnect, () => IsConnected);
            ArmToggleCommand   = new RelayCommand(async () => await SendCommandAsync(IsArmed ? "DISARM" : "ARM"), () => IsConnected);
            SetModeAutoCommand = new RelayCommand(async () => await SendCommandAsync("MODE:AUTO"), () => IsConnected);
            SetModeManualCommand = new RelayCommand(async () => await SendCommandAsync("MODE:MANUAL"), () => IsConnected);
            ReturnToHomeCommand  = new RelayCommand(async () => await SendCommandAsync("RTH"), () => IsConnected);
            EmergencyStopCommand = new RelayCommand(async () => await SendCommandAsync("EMERGENCY_STOP"), () => IsConnected);

            AddLog("System initialized. Awaiting connection.", LogLevel.Info);
        }

        private async Task ConnectAsync()
        {
            try
            {
                AddLog($"Connecting to {Host}:{Port}...", LogLevel.Info);
                await _telemetryService.ConnectAsync(Host, Port);
            }
            catch (Exception ex)
            {
                AddLog($"Connection failed: {ex.Message}", LogLevel.Error);
            }
        }

        private void Disconnect()
        {
            _telemetryService.Disconnect();
            AddLog("Disconnected from UAV simulator.", LogLevel.Warning);
        }

        private async Task SendCommandAsync(string command)
        {
            await _telemetryService.SendCommandAsync(command);
            AddLog($"CMD sent: {command}", LogLevel.Success);
        }

        private void OnTelemetryReceived(TelemetryData data)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Altitude     = data.Altitude;
                Speed        = data.Speed;
                Heading      = data.Heading;
                BatteryLevel = data.BatteryLevel;
                Latitude     = data.Latitude;
                Longitude    = data.Longitude;
                FlightMode   = data.FlightMode;
                UavStatus    = data.Status;

                if (IsArmed != data.IsArmed)
                {
                    IsArmed = data.IsArmed;
                    OnPropertyChanged(nameof(ArmLabel));
                }

                DetectedTargets = new ObservableCollection<DetectedTarget>(data.DetectedTargets);

                if (data.DetectedTargets.Count > 0)
                    AddLog($"TARGET DETECTED: {data.DetectedTargets[0].Label} ({data.DetectedTargets[0].Confidence:P0})", LogLevel.Warning);
            });
        }

        private void OnConnectionStatusChanged(string status)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ConnectionStatus = status;
                OnPropertyChanged(nameof(IsConnected));
                AddLog($"Connection status: {status}", status == "CONNECTED" ? LogLevel.Success : LogLevel.Warning);
            });
        }

        private void AddLog(string message, LogLevel level = LogLevel.Info)
        {
            if (MissionLog.Count >= 200) MissionLog.RemoveAt(0);

            MissionLog.Add(new MissionLogEntry
            {
                Message = message,
                Level = level,
                Timestamp = DateTime.Now
            });
        }

        public void Dispose()
        {
            _telemetryService.Dispose();
        }
    }
}
