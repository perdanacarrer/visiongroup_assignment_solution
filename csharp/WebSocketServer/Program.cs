using WebSocketServer.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddSingleton<ConnectionManager>();
builder.Services.AddSingleton<ChatSocketHandler>();
builder.Services.AddHealthChecks();

var app = builder.Build();

// Serve the static demo chat client from wwwroot/index.html
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(30)
});

app.MapHealthChecks("/health");

app.MapGet("/status", (ConnectionManager connections) => Results.Ok(new
{
    service = "WebSocketServer",
    status = "running",
    activeConnections = connections.ConnectionCount
}));

app.Map("/ws", async (HttpContext context, ChatSocketHandler handler, IHostApplicationLifetime lifetime) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsync("This endpoint only accepts WebSocket connections.");
        return;
    }

    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    await handler.HandleAsync(socket, lifetime.ApplicationStopping);
});

app.Run();

public partial class Program { }
