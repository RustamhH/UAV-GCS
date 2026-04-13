# UAV Ground Control Station (GCS)

A simulated UAV Ground Control Station built in C# / WPF demonstrating real-time command & control of Unmanned Aerial Vehicle systems.

---

## Features

| Feature | Description |
|---|---|
| **Live Telemetry** | Real-time altitude, speed, heading, battery, GPS over TCP |
| **Command & Control** | ARM/DISARM, flight mode switching, Return-to-Home, Emergency Stop |
| **Target Detection Overlay** | Bounding box visualization over surveillance feed |
| **Mission Log** | Color-coded event log with timestamps |
| **Simulated UAV Backend** | TCP server simulating UAV physics and sensor data |

## Architecture

```
UAV-GCS/
├── UAV.GCS.App/              # WPF Application (MVVM)
│   ├── Models/               # TelemetryData, DetectedTarget, MissionLogEntry
│   ├── ViewModels/           # MainViewModel (INotifyPropertyChanged)
│   ├── Views/                # MainWindow.xaml (pure data binding, no code-behind logic)
│   ├── Services/             # TelemetryService (TCP client, async receive loop)
│   └── Commands/             # RelayCommand (ICommand)
└── UAV.GCS.Simulator/        # Console TCP server (UAV physics simulation)
```

**Design patterns used:**
- MVVM (Model-View-ViewModel) — zero business logic in code-behind
- Observer — TelemetryService events notify ViewModel
- Command — ICommand for all user interactions
- Dependency Inversion — services injected/composable

## Running the Project

### Prerequisites
- .NET 8 SDK
- Windows (WPF requirement)

### Steps

**1. Start the simulator first:**
```bash
cd UAV.GCS.Simulator
dotnet run
```
You should see:
```
[SIMULATOR] UAV Telemetry Simulator running on 127.0.0.1:5005
[SIMULATOR] Waiting for GCS connection...
```

**2. Launch the GCS application:**
```bash
cd UAV.GCS.App
dotnet run
```

**3. Connect:**
- Host: `127.0.0.1`, Port: `5005`
- Click **CONNECT**
- Live telemetry begins streaming at 2 Hz

**4. Test commands:**
- Click **ARM** → UAV arms, simulator starts moving
- Click **MODE: AUTO** → autonomous flight simulation begins
- Watch for target detections in the right panel (5% chance per tick)
- Click **⚠ EMERGENCY STOP** → immediate halt

## Communication Protocol

Messages are newline-delimited JSON over TCP.

**Telemetry (Simulator → GCS):** JSON object, 2 Hz
```json
{
  "latitude": 40.409312,
  "longitude": 49.867134,
  "altitude": 87.4,
  "speed": 12.3,
  "heading": 127.5,
  "batteryLevel": 91.2,
  "flightMode": "AUTO",
  "isArmed": true,
  "status": "AUTO MISSION",
  "detectedTargets": [
    { "label": "VEHICLE", "confidence": 0.92, "x": 210, "y": 150, "width": 80, "height": 60 }
  ]
}
```

**Commands (GCS → Simulator):** Plain text, newline-terminated
```
ARM
DISARM
MODE:AUTO
MODE:MANUAL
RTH
EMERGENCY_STOP
```

## Technology Stack

- **Language:** C# 12 / .NET 8
- **UI Framework:** WPF (Windows Presentation Foundation)
- **Pattern:** MVVM with data binding
- **Communication:** TCP sockets (System.Net.Sockets)
- **Serialization:** System.Text.Json
- **Threading:** async/await + Dispatcher for UI thread marshaling
