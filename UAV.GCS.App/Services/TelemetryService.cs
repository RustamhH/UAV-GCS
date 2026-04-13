using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using UAV.GCS.App.Models;

namespace UAV.GCS.App.Services
{
    public class TelemetryService : IDisposable
    {
        private TcpClient? _client;
        private NetworkStream? _stream;
        private CancellationTokenSource? _cts;
        private bool _disposed;

        public event Action<TelemetryData>? TelemetryReceived;
        public event Action<string>? ConnectionStatusChanged;

        public bool IsConnected => _client?.Connected ?? false;

        public async Task ConnectAsync(string host, int port)
        {
            _cts = new CancellationTokenSource();
            _client = new TcpClient();

            await _client.ConnectAsync(host, port);
            _stream = _client.GetStream();

            ConnectionStatusChanged?.Invoke("CONNECTED");
            _ = ListenLoopAsync(_cts.Token);
        }

        private async Task ListenLoopAsync(CancellationToken ct)
        {
            var buffer = new byte[4096];
            var messageBuffer = new StringBuilder();

            try
            {
                while (!ct.IsCancellationRequested && _stream != null)
                {
                    int bytesRead = await _stream.ReadAsync(buffer, ct);
                    if (bytesRead == 0) break;

                    messageBuffer.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));
                    string raw = messageBuffer.ToString();

                    int newlineIndex;
                    while ((newlineIndex = raw.IndexOf('\n')) >= 0)
                    {
                        string json = raw[..newlineIndex].Trim();
                        raw = raw[(newlineIndex + 1)..];

                        if (!string.IsNullOrWhiteSpace(json))
                        {
                            var data = JsonSerializer.Deserialize<TelemetryData>(json,
                                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                            if (data != null)
                                TelemetryReceived?.Invoke(data);
                        }
                    }

                    messageBuffer.Clear();
                    messageBuffer.Append(raw);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception)
            {
                ConnectionStatusChanged?.Invoke("DISCONNECTED");
            }
        }

        public async Task SendCommandAsync(string command)
        {
            if (_stream == null || !IsConnected) return;

            var bytes = Encoding.UTF8.GetBytes(command + "\n");
            await _stream.WriteAsync(bytes);
        }

        public void Disconnect()
        {
            _cts?.Cancel();
            _stream?.Close();
            _client?.Close();
            ConnectionStatusChanged?.Invoke("DISCONNECTED");
        }

        public void Dispose()
        {
            if (_disposed) return;
            Disconnect();
            _cts?.Dispose();
            _stream?.Dispose();
            _client?.Dispose();
            _disposed = true;
        }
    }
}
