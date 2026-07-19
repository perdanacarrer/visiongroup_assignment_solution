using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace WebSocketServer.Services;

/// <summary>
/// Tracks all currently-connected WebSocket clients and provides broadcast /
/// targeted-send helpers. Registered as a singleton so all requests share one
/// instance of the connection table.
/// </summary>
public class ConnectionManager
{
    private readonly ConcurrentDictionary<string, WebSocket> _sockets = new();
    private readonly ILogger<ConnectionManager> _logger;

    public ConnectionManager(ILogger<ConnectionManager> logger)
    {
        _logger = logger;
    }

    public int ConnectionCount => _sockets.Count;

    public string AddSocket(WebSocket socket)
    {
        var id = Guid.NewGuid().ToString("N");
        _sockets.TryAdd(id, socket);
        _logger.LogInformation("Client {ConnectionId} connected. Total connections: {Count}", id, _sockets.Count);
        return id;
    }

    public void RemoveSocket(string id)
    {
        if (_sockets.TryRemove(id, out _))
        {
            _logger.LogInformation("Client {ConnectionId} disconnected. Total connections: {Count}", id, _sockets.Count);
        }
    }

    /// <summary>Sends a text message to every connected, open socket except (optionally) the sender.</summary>
    public async Task BroadcastAsync(string message, string? excludeId = null, CancellationToken cancellationToken = default)
    {
        var bytes = Encoding.UTF8.GetBytes(message);
        var segment = new ArraySegment<byte>(bytes);

        foreach (var (id, socket) in _sockets)
        {
            if (id == excludeId || socket.State != WebSocketState.Open)
            {
                continue;
            }

            try
            {
                await socket.SendAsync(segment, WebSocketMessageType.Text, endOfMessage: true, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send to client {ConnectionId}; removing it.", id);
                RemoveSocket(id);
            }
        }
    }

    public async Task SendToAsync(string id, string message, CancellationToken cancellationToken = default)
    {
        if (_sockets.TryGetValue(id, out var socket) && socket.State == WebSocketState.Open)
        {
            var bytes = Encoding.UTF8.GetBytes(message);
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken);
        }
    }
}
