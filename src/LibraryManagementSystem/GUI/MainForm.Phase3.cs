using LibraryManagementSystem.Network;
using LibraryManagementSystem.Services;
using System.Text;

namespace LibraryManagementSystem.UI;

public partial class MainForm
{
    private LibraryNetworkServer? _networkServer;
    private PersistentLibraryClient? _networkClient;
    private CancellationTokenSource? _auditCts;
    private bool _phase3Closing;
    private void OnPhase3UI(Action action)
    {
        if (_phase3Closing || IsDisposed || !IsHandleCreated) return;
        try
        {
            if (InvokeRequired) BeginInvoke(new Action(() => { if (!_phase3Closing && !IsDisposed) action(); }));
            else action();
        }
        catch (InvalidOperationException) { }
    }
    private static Button PhaseButton(string text) => new() { Text = text, AutoSize = true, Height = 32, Padding = new Padding(5, 0, 5, 0) };
    private static FlowLayoutPanel PhaseRow() => new() { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = false, Padding = new Padding(4) };
    private static TextBox PhaseLog() => new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, Dock = DockStyle.Fill, WordWrap = false };
    private static Label PhaseLabel(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(5, 10, 5, 0) };
    private static void AppendPhaseLog(TextBox box, string text)
    {
        if (box.TextLength > 100000) box.Clear();
        box.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}");
    }
    private void InitializePhase3()
    {
        _networkServer = new LibraryNetworkServer(_bookService, _circulationService, _reportService);
        var page = new TabPage("Network & Background Tasks") { Name = "pageNetwork", BackColor = Color.White, Padding = new Padding(8) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7 };
        foreach (int height in new[] { 42, 42, 0, 42, 42, 0, 48 })
            layout.RowStyles.Add(height == 0 ? new RowStyle(SizeType.Percent, 50) : new RowStyle(SizeType.Absolute, height));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        page.Controls.Add(layout); tabMain.TabPages.Add(page);
        var serverRow = PhaseRow(); var noticeRow = PhaseRow(); var clientRow = PhaseRow(); var commandRow = PhaseRow(); var auditRow = PhaseRow();
        var serverLog = PhaseLog(); var clientLog = PhaseLog();
        layout.Controls.Add(serverRow, 0, 0); layout.Controls.Add(noticeRow, 0, 1); layout.Controls.Add(serverLog, 0, 2);
        layout.Controls.Add(clientRow, 0, 3); layout.Controls.Add(commandRow, 0, 4); layout.Controls.Add(clientLog, 0, 5); layout.Controls.Add(auditRow, 0, 6);
        var serverPort = new NumericUpDown { Minimum = 1024, Maximum = 65535, Value = 8888, Width = 75 };
        var start = PhaseButton("Start Server"); var stop = PhaseButton("Stop Server"); stop.Enabled = false;
        var serverStatus = PhaseLabel("Server stopped | Clients: 0");
        serverRow.Controls.AddRange(new Control[] { PhaseLabel("Server port"), serverPort, start, stop, serverStatus });
        var notice = new TextBox { Width = 350, PlaceholderText = "Library announcement" };
        var broadcast = PhaseButton("Broadcast"); broadcast.Enabled = false;
        noticeRow.Controls.AddRange(new Control[] { notice, broadcast });
        void UpdateServer() => OnPhase3UI(() => { serverStatus.Text = $"Server {(_networkServer.IsRunning ? "listening" : "stopped")} | Clients: {_networkServer.ClientCount}"; });
        _networkServer.LogMessage += msg => OnPhase3UI(() => AppendPhaseLog(serverLog, msg));
        _networkServer.ClientsChanged += UpdateServer;
        start.Click += (_, _) => { try { _networkServer.Start((int)serverPort.Value); start.Enabled = false; stop.Enabled = broadcast.Enabled = true; serverPort.Enabled = false; UpdateServer(); } catch (Exception ex) { AppendPhaseLog(serverLog, ex.Message); } };
        stop.Click += (_, _) => { _networkServer.Stop(); start.Enabled = serverPort.Enabled = true; stop.Enabled = broadcast.Enabled = false; UpdateServer(); };
        broadcast.Click += async (_, _) => { try { if (!string.IsNullOrWhiteSpace(notice.Text)) await _networkServer.BroadcastAsync(notice.Text); } catch (Exception ex) { AppendPhaseLog(serverLog, ex.Message); } };
        var host = new TextBox { Text = "127.0.0.1", Width = 120 }; var port = new NumericUpDown { Minimum = 1024, Maximum = 65535, Value = 8888, Width = 75 };
        var connect = PhaseButton("Connect"); var disconnect = PhaseButton("Disconnect"); disconnect.Enabled = false;
        var clientStatus = PhaseLabel("Disconnected");
        clientRow.Controls.AddRange(new Control[] { PhaseLabel("Client host"), host, port, connect, disconnect, clientStatus });
        var command = new TextBox { Text = "SEARCH Clean Code", Width = 240 }; var send = PhaseButton("Send"); send.Enabled = false;
        var help = PhaseButton("HELP"); var stats = PhaseButton("STATS"); help.Enabled = stats.Enabled = false;
        commandRow.Controls.AddRange(new Control[] { command, send, help, stats, PhaseLabel("PING / SEARCH / CHECK / STATS / QUIT") });
        void ClientState(bool connected) { connect.Enabled = host.Enabled = port.Enabled = !connected; disconnect.Enabled = send.Enabled = help.Enabled = stats.Enabled = connected; clientStatus.Text = connected ? "Connected" : "Disconnected"; }
        connect.Click += async (_, _) =>
        {
            connect.Enabled = host.Enabled = port.Enabled = false; disconnect.Enabled = true; clientStatus.Text = "Connecting...";
            var client = new PersistentLibraryClient(); _networkClient = client;
            client.MessageReceived += msg => OnPhase3UI(() => AppendPhaseLog(clientLog, msg));
            client.Disconnected += () => OnPhase3UI(() => { if (_networkClient == client) { _networkClient = null; ClientState(false); AppendPhaseLog(clientLog, "Connection closed."); } });
            try { await client.ConnectAsync(host.Text.Trim(), (int)port.Value); if (_networkClient == client && !_phase3Closing) ClientState(true); }
            catch (Exception ex) { client.Dispose(); if (_networkClient == client && !_phase3Closing) { _networkClient = null; ClientState(false); AppendPhaseLog(clientLog, ex.Message); } }
        };
        disconnect.Click += (_, _) => { var old = _networkClient; _networkClient = null; old?.Dispose(); ClientState(false); AppendPhaseLog(clientLog, "Disconnected locally."); };
        async Task Send(string value) { try { var client = _networkClient; if (client == null) return; await client.SendAsync(value); if (!_phase3Closing) AppendPhaseLog(clientLog, "> " + value); } catch (Exception ex) { if (!_phase3Closing) AppendPhaseLog(clientLog, ex.Message); } }
        send.Click += async (_, _) => await Send(command.Text); help.Click += async (_, _) => await Send("HELP"); stats.Click += async (_, _) => await Send("STATS");
        var audit = PhaseButton("Run Inventory Audit"); var cancel = PhaseButton("Cancel Audit"); cancel.Enabled = false;
        var progress = new ProgressBar { Width = 180, Height = 25, Maximum = 100 }; var auditStatus = PhaseLabel("Ready");
        auditRow.Controls.AddRange(new Control[] { audit, cancel, progress, auditStatus });
        audit.Click += async (_, _) =>
        {
            if (_auditCts != null) return;
            using var cts = new CancellationTokenSource(); _auditCts = cts;
            audit.Enabled = false; cancel.Enabled = true; progress.Value = 0; auditStatus.Text = "Reading catalog...";
            var reporter = new Progress<int>(value => { if (!_phase3Closing && _auditCts == cts) { progress.Value = value; auditStatus.Text = $"Auditing: {value}%"; } });
            try
            {
                var result = await InventoryAudit.RunAsync(_bookRepo, reporter, cts.Token);
                if (!_phase3Closing) { progress.Value = 100; auditStatus.Text = "Audit complete"; AppendPhaseLog(clientLog, result); }
            }
            catch (OperationCanceledException) { if (!_phase3Closing) auditStatus.Text = "Audit cancelled"; }
            catch (Exception ex) { if (!_phase3Closing) { auditStatus.Text = "Audit failed"; AppendPhaseLog(clientLog, ex.Message); } }
            finally { _auditCts = null; if (!_phase3Closing) { audit.Enabled = true; cancel.Enabled = false; } }
        };
        cancel.Click += (_, _) => _auditCts?.Cancel();
    }
    private void ClosePhase3()
    {
        _phase3Closing = true; _auditCts?.Cancel(); _networkClient?.Dispose(); _networkServer?.Stop();
    }
}
