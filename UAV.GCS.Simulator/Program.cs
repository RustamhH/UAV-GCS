using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace UAV.GCS.Simulator
{
    class Program
    {
        static readonly Random _rng = new();

        static double _lat = 40.4093;  
        static double _lon = 49.8671;
        static double _altitude = 0;
        static double _speed = 0;
        static double _heading = 45;
        static double _battery = 100;
        static string _mode = "MANUAL";
        static bool _isArmed = false;
        static string _status = "IDLE";

        static async Task Main()
        {
            var listener = new TcpListener(IPAddress.Loopback, 5005);
            listener.Start();
            Console.WriteLine("[SIMULATOR] UAV Telemetry Simulator running on 127.0.0.1:5005");
            Console.WriteLine("[SIMULATOR] Waiting for GCS connection...");

            while (true)
            {
                var client = await listener.AcceptTcpClientAsync();
                Console.WriteLine($"[SIMULATOR] GCS connected: {client.Client.RemoteEndPoint}");
                _ = HandleClientAsync(client);
            }
        }

        static async Task HandleClientAsync(TcpClient client)
        {
            using var stream = client.GetStream();
            var reader = new StreamReader(stream, Encoding.UTF8);

            _ = EmitTelemetryAsync(stream, client);

      
            try
            {
                while (client.Connected)
                {
                    string? line = await reader.ReadLineAsync();
                    if (line == null) break;

                    Console.WriteLine($"[CMD RECEIVED] {line}");
                    ProcessCommand(line.Trim().ToUpper());
                }
            }
            catch { }

            Console.WriteLine("[SIMULATOR] GCS disconnected.");
        }

        static void ProcessCommand(string cmd)
        {
            switch (cmd)
            {
                case "ARM":
                    _isArmed = true;
                    _status = "ARMED";
                    Console.WriteLine("[SIMULATOR] Vehicle ARMED");
                    break;

                case "DISARM":
                    _isArmed = false;
                    _status = "DISARMED";
                    _speed = 0;
                    Console.WriteLine("[SIMULATOR] Vehicle DISARMED");
                    break;

                case "MODE:AUTO":
                    _mode = "AUTO";
                    _status = "AUTO MISSION";
                    Console.WriteLine("[SIMULATOR] Mode set to AUTO");
                    break;

                case "MODE:MANUAL":
                    _mode = "MANUAL";
                    _status = _isArmed ? "ARMED" : "IDLE";
                    Console.WriteLine("[SIMULATOR] Mode set to MANUAL");
                    break;

                case "RTH":
                    _mode = "RTH";
                    _status = "RETURNING HOME";
                    Console.WriteLine("[SIMULATOR] Return to Home initiated");
                    break;

                case "EMERGENCY_STOP":
                    _isArmed = false;
                    _mode = "MANUAL";
                    _status = "EMERGENCY STOP";
                    _speed = 0;
                    Console.WriteLine("[SIMULATOR] ⚠ EMERGENCY STOP");
                    break;
            }
        }

        static async Task EmitTelemetryAsync(NetworkStream stream, TcpClient client)
        {
            var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

            try
            {
                while (client.Connected)
                {
                    if (_isArmed && _mode == "AUTO")
                    {
                        _altitude  = Math.Min(_altitude + _rng.NextDouble() * 2, 120);
                        _speed     = Math.Clamp(_speed + (_rng.NextDouble() - 0.3) * 2, 0, 25);
                        _heading   = (_heading + _rng.NextDouble() * 5 - 2) % 360;
                        _lat      += _rng.NextDouble() * 0.0001 - 0.00005;
                        _lon      += _rng.NextDouble() * 0.0001 - 0.00005;
                    }
                    else if (_isArmed && _mode == "MANUAL")
                    {
                        _altitude  = Math.Max(0, _altitude + _rng.NextDouble() * 3 - 1);
                        _speed     = Math.Clamp(_speed + (_rng.NextDouble() - 0.4) * 1.5, 0, 15);
                    }
                    else if (_mode == "RTH")
                    {
                        _altitude  = Math.Max(0, _altitude - 1.5);
                        _speed     = 8;
                        if (_altitude <= 0) { _isArmed = false; _status = "LANDED"; _mode = "MANUAL"; }
                    }

                    _battery = Math.Max(0, _battery - (_isArmed ? 0.02 : 0.001));

                    var targets = new List<object>();
                    if (_isArmed && _rng.NextDouble() < 0.05)
                    {
                        targets.Add(new
                        {
                            label = _rng.Next(3) switch { 0 => "VEHICLE", 1 => "PERSON", _ => "OBJECT" },
                            confidence = 0.7 + _rng.NextDouble() * 0.29,
                            x = _rng.Next(50, 500),
                            y = _rng.Next(50, 350),
                            width = _rng.Next(60, 140),
                            height = _rng.Next(60, 120)
                        });
                    }

                    var telemetry = new
                    {
                        latitude      = Math.Round(_lat, 6),
                        longitude     = Math.Round(_lon, 6),
                        altitude      = Math.Round(_altitude, 1),
                        speed         = Math.Round(_speed, 1),
                        heading       = Math.Round(_heading, 1),
                        batteryLevel  = Math.Round(_battery, 1),
                        flightMode    = _mode,
                        isArmed       = _isArmed,
                        status        = _status,
                        detectedTargets = targets,
                        timestamp     = DateTime.UtcNow
                    };

                    string json = JsonSerializer.Serialize(telemetry, options);
                    byte[] bytes = Encoding.UTF8.GetBytes(json + "\n");
                    await stream.WriteAsync(bytes);

                    await Task.Delay(500); 
                }
            }
            catch { }
        }
    }
}
