using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace WebSocketServer.Services;

/// <summary>
/// Outgoing/incoming wire format for chat messages. Kept tiny and explicit
/// rather than passing raw strings around.
/// </summary>
public record ChatMessage(string Type, string? User, string? Text, DateTimeOffset Timestamp);

/// <summary>
/// Reads frames off a single accepted WebSocket until it closes, and
/// broadcasts well-formed chat messages to every other connected client.
/// One instance of this handler's logic runs per connection (it holds no
/// per-instance state itself, so it is registered as a singleton service).
/// </summary>
public class ChatSocketHandler
{
    private readonly ConnectionManager _connections;
    private readonly ILogger<ChatSocketHandler> _logger;
    private const int MaxMessageBytes = 4 * 1024; // 4 KB — plenty for a chat demo, prevents abuse

    public ChatSocketHandler(ConnectionManager connections, ILogger<ChatSocketHandler> logger)
    {
        _connections = connections;
        _logger = logger;
    }

    public async Task HandleAsync(WebSocket socket, CancellationToken serverShutdown)
    {
        var connectionId = _connections.AddSocket(socket);
        var buffer = new byte[MaxMessageBytes];

        try
        {
            await _connections.BroadcastAsync(
                Serialize(new ChatMessage("system", null, $"A user joined ({_connections.ConnectionCount} online)", DateTimeOffset.UtcNow)),
                excludeId: connectionId,
                serverShutdown);

            while (socket.State == WebSocketState.Open && !serverShutdown.IsCancellationRequested)
            {
                using var ms = new MemoryStream();
                WebSocketReceiveResult result;

                do
                {
                    result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), serverShutdown);

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by client", serverShutdown);
                        return;
                    }

                    ms.Write(buffer, 0, result.Count);
                } while (!result.EndOfMessage);

                var text = Encoding.UTF8.GetString(ms.ToArray());
                if (string.IsNullOrWhiteSpace(text))
                {
                    continue;
                }

                _logger.LogInformation("Received {ByteCount} bytes from {ConnectionId}", text.Length, connectionId);

                var outgoing = new ChatMessage("message", connectionId[..8], text, DateTimeOffset.UtcNow);
                await _connections.BroadcastAsync(Serialize(outgoing), excludeId: null, serverShutdown);
            }
        }
        catch (OperationCanceledException)
        {
            // Server is shutting down — nothing to do.
        }
        catch (WebSocketException ex)
        {
            _logger.LogInformation("Connection {ConnectionId} closed abnormally: {Message}", connectionId, ex.Message);
        }
        finally
        {
            _connections.RemoveSocket(connectionId);
            if (socket.State != WebSocketState.Closed && socket.State != WebSocketState.Aborted)
            {
                try
                {
                    await socket.CloseAsync(WebSocketCloseStatus.EndpointUnavailable, "Server closing connection", CancellationToken.None);
                }
                catch
                {
                    // Best-effort close; socket may already be gone.
                }
            }
        }
    }

    private static string Serialize(ChatMessage message) =>
        JsonSerializer.Serialize(message, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
}
