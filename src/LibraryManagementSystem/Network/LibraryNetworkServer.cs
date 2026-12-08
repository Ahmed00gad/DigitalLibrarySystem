using System.Net;
using System.Net.Sockets;
using System.Text;
using LibraryManagementSystem.Services;

namespace LibraryManagementSystem.Network;

public class LibraryNetworkServer
{
    private readonly IBookService _bookService;
    private readonly ICirculationService _circulationService;
    private readonly IReportService _reportService;

    private readonly object _gate = new();
    private Session? _session;
    private sealed class Session(TcpListener listener)
    {
        public TcpListener Listener = listener;
        public CancellationTokenSource Cancellation = new();
        public HashSet<Peer> Clients = new();
    }
    private sealed class Peer(TcpClient client)
    {
        public TcpClient Client = client;
        public SemaphoreSlim WriteGate = new(1);
        public StreamWriter? Writer;
        public async Task SendAsync(string text, CancellationToken token)
        {
            await WriteGate.WaitAsync(token);
            try { await Writer!.WriteLineAsync(text.Replace("\r", " ").Replace("\n", " ").AsMemory(), token); }
            finally { WriteGate.Release(); }
        }
    }
    public bool IsRunning { get { lock (_gate) return _session != null; } }
    public int Port { get; private set; }
    public int ClientCount { get { lock (_gate) return _session?.Clients.Count ?? 0; } }
    public event Action<string>? LogMessage;
    public event Action<string>? ClientConnected;
    public event Action? ClientsChanged;

    public LibraryNetworkServer(IBookService bookService, ICirculationService circulationService, IReportService reportService)
    {
        _bookService = bookService; _circulationService = circulationService; _reportService = reportService;
    }
    public void Start(int port = 8888)
    {
        lock (_gate)
        {
            if (_session != null) return;
            var listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();
            Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            var session = new Session(listener);
            _session = session;
            _ = Task.Run(() => AcceptClientsAsync(session));
        }
        LogMessage?.Invoke($"Listening on 127.0.0.1:{Port}");
    }
    public void Stop()
    {
        Session? session; Peer[] peers;
        lock (_gate)
        {
            session = _session;
            if (session == null) return;
            _session = null;
            peers = session.Clients.ToArray();
        }
        session.Cancellation.Cancel();
        session.Listener.Stop();
        foreach (var peer in peers) peer.Client.Dispose();
        ClientsChanged?.Invoke();
        LogMessage?.Invoke("Server stopped.");
    }
    private async Task AcceptClientsAsync(Session session)
    {
        var token = session.Cancellation.Token;
        var handlers = new List<Task>();
        try
        {
            while (!token.IsCancellationRequested)
            {
                var client = await session.Listener.AcceptTcpClientAsync(token);
                var peer = new Peer(client);
                handlers.RemoveAll(t => t.IsCompleted);
                handlers.Add(Task.Run(() => HandleClientAsync(session, peer)));
            }
        }
        catch (Exception) when (token.IsCancellationRequested) { }
        catch (Exception ex) { LogMessage?.Invoke($"Accept error: {ex.Message}"); }
        finally { await Task.WhenAll(handlers); }
    }
    private async Task HandleClientAsync(Session session, Peer peer)
    {
        var token = session.Cancellation.Token;
        string endpoint = "unknown";
        try
        {
            using var client = peer.Client;
            endpoint = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
            using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
            peer.Writer = writer;
            await peer.SendAsync("200 DIGITAL_LIBRARY_SERVER_READY (Type HELP for command list)", token);
            lock (_gate)
            {
                if (_session != session || token.IsCancellationRequested) return;
                session.Clients.Add(peer);
            }
            ClientConnected?.Invoke(endpoint); ClientsChanged?.Invoke();
            LogMessage?.Invoke($"Connected: {endpoint}");
            while (!token.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(token);
                if (line == null) break;
                LogMessage?.Invoke($"[{endpoint}] {line}");
                // Network access is read-only and excludes member-identifying loan details.
                var response = line.Trim().StartsWith("OVERDUE", StringComparison.OrdinalIgnoreCase)
                    ? "403 OVERDUE available in local authenticated GUI only"
                    : await ProcessCommandAsync(line.Trim());
                await peer.SendAsync(response, token);
                if (line.Trim().Equals("QUIT", StringComparison.OrdinalIgnoreCase)) break;
            }
        }
        catch (Exception) when (token.IsCancellationRequested) { }
        catch (Exception ex) { LogMessage?.Invoke($"[{endpoint}] Network error: {ex.Message}"); }
        finally
        {
            lock (_gate) session.Clients.Remove(peer);
            ClientsChanged?.Invoke(); LogMessage?.Invoke($"Disconnected: {endpoint}");
        }
    }
    public async Task BroadcastAsync(string message)
    {
        Peer[] peers; CancellationToken token;
        lock (_gate)
        {
            if (_session == null) throw new InvalidOperationException("Start the server first.");
            peers = _session.Clients.ToArray(); token = _session.Cancellation.Token;
        }
        await Task.WhenAll(peers.Select(async peer =>
        {
            try { await peer.SendAsync("NOTICE " + message, token); }
            catch (Exception ex) { LogMessage?.Invoke($"Broadcast failed: {ex.Message}"); }
        }));
        LogMessage?.Invoke($"Broadcast attempted to {peers.Length} clients.");
    }

    public async Task<string> ProcessCommandAsync(string commandLine)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
            return "400 EMPTY_COMMAND";

        var parts = commandLine.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var cmd = parts[0].ToUpperInvariant();
        var arg = parts.Length > 1 ? parts[1].Trim() : "";

        try
        {
            switch (cmd)
            {
                case "PING":
                    return "PONG 1.0 (Digital Library Server Online)";

                case "HELP":
                    return "COMMANDS: PING | SEARCH <query> | CHECK <isbn> | STATS | QUIT (OVERDUE is local only)";

                case "SEARCH":
                    if (string.IsNullOrWhiteSpace(arg))
                        return "400 SEARCH requires query parameter. Usage: SEARCH <title or author>";
                    var searchResults = await _bookService.SearchBooksAsync(arg);
                    if (searchResults.Count == 0)
                        return "404 NO_MATCHES_FOUND";
                    var sbSearch = new StringBuilder();
                    sbSearch.Append($"200 FOUND {searchResults.Count} BOOKS: ");
                    foreach (var b in searchResults.Take(5))
                    {
                        sbSearch.Append($"[{b.Id}] \"{b.Title}\" by {b.Author} (Avail: {b.CopiesAvailable}/{b.TotalCopies}); ");
                    }
                    return sbSearch.ToString();

                case "CHECK":
                    if (string.IsNullOrWhiteSpace(arg))
                        return "400 CHECK requires ISBN. Usage: CHECK <isbn>";
                    var book = await _bookService.GetBookByIsbnAsync(arg);
                    if (book == null)
                        return $"404 BOOK_NOT_FOUND (ISBN: {arg})";
                    return $"200 \"{book.Title}\" by {book.Author} | Status: {(book.IsAvailable ? "AVAILABLE" : "OUT_OF_STOCK")} | Copies: {book.CopiesAvailable}/{book.TotalCopies} | Shelf: {book.LocationRack}";

                case "STATS":
                    var stats = await _reportService.GetStatisticsAsync();
                    return $"200 STATS: Books={stats.TotalBooks}, TotalCopies={stats.TotalCopies}, Available={stats.AvailableCopies}, ActiveMembers={stats.ActiveMembers}, ActiveLoans={stats.ActiveLoans}, Overdue={stats.OverdueLoans}, FinesAccrued=${stats.TotalFinesAccrued:F2}";

                case "OVERDUE":
                    var overdues = await _circulationService.GetOverdueLoansAsync();
                    if (overdues.Count == 0)
                        return "200 NO_OVERDUE_LOANS";
                    var sbOverdue = new StringBuilder($"200 OVERDUE_COUNT={overdues.Count}: ");
                    foreach (var o in overdues.Take(5))
                    {
                        sbOverdue.Append($"[Loan #{o.Id}] \"{o.BookTitle}\" borrowed by {o.MemberName} (Overdue: {o.OverdueDays} days, Fine: ${o.FineAmount:F2}); ");
                    }
                    return sbOverdue.ToString();

                case "QUIT":
                    return "200 GOODBYE";

                default:
                    return $"400 UNKNOWN_COMMAND '{cmd}'. Type HELP for options.";
            }
        }
        catch (Exception ex)
        {
            return $"500 SERVER_ERROR: {ex.Message}";
        }
    }

    private static string Truncate(string str, int maxLen)
    {
        if (str.Length <= maxLen) return str;
        return str.Substring(0, maxLen) + "...";
    }
}
