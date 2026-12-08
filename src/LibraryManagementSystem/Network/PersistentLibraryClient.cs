using System.Net.Sockets;
using System.Text;
namespace LibraryManagementSystem.Network;

public sealed class PersistentLibraryClient : IDisposable
{
    private readonly TcpClient _client = new();
    private readonly CancellationTokenSource _cts = new();
    private readonly SemaphoreSlim _sendGate = new(1);
    private StreamWriter? _writer;
    public event Action<string>? MessageReceived;
    public event Action? Disconnected;
    public async Task ConnectAsync(string host, int port)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));
        await _client.ConnectAsync(host, port, timeout.Token);
        var stream = _client.GetStream();
        _writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
        _ = Task.Run(() => ReceiveAsync(stream));
    }
    private async Task ReceiveAsync(NetworkStream stream)
    {
        try
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
            while (!_cts.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(_cts.Token);
                if (line == null) break;
                MessageReceived?.Invoke(line);
            }
        }
        catch (Exception ex) when (!_cts.IsCancellationRequested) { MessageReceived?.Invoke("Network error: " + ex.Message); }
        catch (Exception) when (_cts.IsCancellationRequested) { }
        finally { Dispose(); Disconnected?.Invoke(); }
    }
    public async Task SendAsync(string command)
    {
        if (string.IsNullOrWhiteSpace(command) || command.Contains('\n') || command.Contains('\r')) throw new ArgumentException("Enter one nonempty command.");
        await _sendGate.WaitAsync(_cts.Token);
        try { await (_writer ?? throw new InvalidOperationException("Connect first.")).WriteLineAsync(command.AsMemory(), _cts.Token); }
        finally { _sendGate.Release(); }
    }
    public void Dispose() { _cts.Cancel(); _client.Dispose(); }
}
