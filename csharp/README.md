# C# Requirements Assignment

Two independent ASP.NET Core 8 apps, both designed to run on a Unix-based OS
(macOS or WSL Ubuntu), with Docker as an alternative deployment path:

- **`RestApi/`** — a REST API (CRUD "Tasks" resource) backed by SQLite via
  EF Core, with Swagger, health checks, CORS, and centralized error handling.
- **`WebSocketServer/`** — a native ASP.NET Core WebSocket chat server
  (broadcast to all connected clients) with a tiny browser test client.
- **`RestApi.Tests/`** — xUnit unit tests for the REST API's data layer.

> **Note on verification:** these projects were hand-written in an
> environment without the .NET SDK available to compile/run them directly,
> so they have **not** been build-verified by the assistant. They follow
> standard, well-known ASP.NET Core 8 minimal-API patterns and should build
> cleanly, but please run `dotnet build` first thing and let me know if
> anything needs adjusting.

---

## Prerequisites

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0):

**macOS**
```bash
brew install --cask dotnet-sdk
```

**WSL Ubuntu**
```bash
sudo apt-get update && sudo apt-get install -y dotnet-sdk-8.0
```

Verify:
```bash
dotnet --version   # should print 8.x
```

---

## 1. REST API

### Run locally
```bash
cd csharp/RestApi
dotnet restore
dotnet build
dotnet run
```
By default it listens on **http://0.0.0.0:5000**. On first run it creates a
local `app.db` SQLite file with two seeded sample tasks.

- Swagger UI (interactive docs): http://127.0.0.1:5000/swagger
- Health check: http://127.0.0.1:5000/health

### Try it
```bash
curl http://127.0.0.1:5000/api/tasks

curl -X POST http://127.0.0.1:5000/api/tasks \
  -H "Content-Type: application/json" \
  -d '{"title":"Write documentation","description":"Document the endpoints"}'

curl -X PUT http://127.0.0.1:5000/api/tasks/1 \
  -H "Content-Type: application/json" \
  -d '{"title":"Explore the REST API","description":"Done!","isCompleted":true}'

curl -X DELETE http://127.0.0.1:5000/api/tasks/2
```
Or open `RestApi.http` in VS Code with the "REST Client" extension and click
"Send Request" above each block.

### Run the tests
```bash
cd csharp/RestApi.Tests
dotnet test
```

### Endpoints

| Method | Path              | Description              |
|--------|-------------------|---------------------------|
| GET    | `/`                | Service info              |
| GET    | `/health`          | Health check               |
| GET    | `/api/tasks`       | List tasks (optional `?completed=true\|false`) |
| GET    | `/api/tasks/{id}`  | Get one task               |
| POST   | `/api/tasks`       | Create a task               |
| PUT    | `/api/tasks/{id}`  | Update a task               |
| DELETE | `/api/tasks/{id}`  | Delete a task               |

### Design notes / best practices applied
- Minimal-API endpoints grouped in `Endpoints/TaskEndpoints.cs`, kept out of
  `Program.cs` for readability.
- `TypedResults` used throughout so response shapes are visible in Swagger.
- EF Core with SQLite for a real, file-backed store (swap to Postgres/MySQL
  by changing one line in `Program.cs` + connection string in
  `appsettings.json` — no other code changes needed).
- Centralized exception-handling middleware so unhandled errors never leak
  stack traces, and every error response includes a `traceId` for log
  correlation.
- Request/response DTOs (`CreateTaskRequest`/`UpdateTaskRequest`) separate
  from the EF entity, so clients can never set `Id`/`CreatedAt` directly.
- `/health` endpoint for container orchestrators / load balancers.
- CORS enabled (open, for demo purposes — lock down `AllowedOrigins` for a
  real deployment).
- Runs as a non-root user inside the Docker image.
- Unit tests for the data-access logic.

---

## 2. WebSocket Server

### Run locally
```bash
cd csharp/WebSocketServer
dotnet restore
dotnet build
dotnet run
```
Listens on **http://0.0.0.0:5100**.

- Browser demo client: http://127.0.0.1:5100/ (open it in two tabs to see
  broadcast messaging between "users")
- WebSocket endpoint: `ws://127.0.0.1:5100/ws`
- Status: http://127.0.0.1:5100/status
- Health check: http://127.0.0.1:5100/health

### Try it from the command line
Using [`websocat`](https://github.com/vi/websocat) (`brew install websocat`
/ `sudo apt install websocat`, or download the binary):
```bash
websocat ws://127.0.0.1:5100/ws
# type a message and press Enter — open a second terminal with the same
# command to see the broadcast arrive in both
```

### Design notes / best practices applied
- Uses ASP.NET Core's native `System.Net.WebSockets` support
  (`app.UseWebSockets()`), no external WebSocket library needed.
- `ConnectionManager` (singleton, `ConcurrentDictionary`-backed) tracks
  live connections thread-safely and handles broadcast + targeted send,
  removing dead sockets automatically on send failure.
- `ChatSocketHandler` owns the receive loop for a single connection:
  buffers multi-frame messages correctly (`EndOfMessage` handling), caps
  message size (4 KB) to avoid abuse, and always cleans up
  (`finally` block closes the socket and removes it from the manager) even
  on abrupt disconnects.
- Keep-alive ping/pong configured (`KeepAliveInterval = 30s`) so dead
  connections behind proxies/load balancers get detected and cleaned up.
- Graceful shutdown: the receive loop observes
  `IHostApplicationLifetime.ApplicationStopping`, so `Ctrl+C` / `docker
  stop` don't leave sockets hanging.
- `/health` and `/status` endpoints for monitoring.

---

## 3. Docker (optional, containerized Linux deployment)

Each app has its own multi-stage `Dockerfile` (SDK to build, slim ASP.NET
runtime image to run, non-root user).

```bash
# REST API
cd csharp/RestApi
docker build -t task-rest-api .
docker run --rm -p 5000:5000 task-rest-api
# -> http://127.0.0.1:5000/swagger

# WebSocket server
cd csharp/WebSocketServer
docker build -t chat-websocket-server .
docker run --rm -p 5100:5100 chat-websocket-server
# -> http://127.0.0.1:5100
```

---

## 4. systemd (optional, bare-metal Linux deployment)

Example unit files are in `deploy/`. After publishing each app
(`dotnet publish -c Release -o /opt/<name>`), install and start them:
```bash
sudo cp deploy/restapi.service /etc/systemd/system/
sudo cp deploy/websocketserver.service /etc/systemd/system/
sudo systemctl daemon-reload
sudo systemctl enable --now restapi websocketserver
sudo systemctl status restapi websocketserver
```

---

## Project layout
```
csharp/
├── CSharpAssignment.sln
├── RestApi/                  # REST API
│   ├── Program.cs
│   ├── Models/TaskItem.cs
│   ├── Data/AppDbContext.cs
│   ├── Endpoints/TaskEndpoints.cs
│   ├── Middleware/ExceptionHandlingMiddleware.cs
│   ├── Dockerfile
│   └── RestApi.http
├── RestApi.Tests/            # xUnit tests
├── WebSocketServer/           # WebSocket chat server
│   ├── Program.cs
│   ├── Services/ConnectionManager.cs
│   ├── Services/ChatSocketHandler.cs
│   ├── wwwroot/index.html     # browser test client
│   └── Dockerfile
└── deploy/
    ├── restapi.service
    └── websocketserver.service
```
