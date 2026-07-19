using Microsoft.EntityFrameworkCore;
using RestApi.Data;
using RestApi.Endpoints;
using RestApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ---- Logging -----------------------------------------------------------
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// ---- Services ------------------------------------------------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Task REST API",
        Version = "v1",
        Description = "A minimal, best-practices ASP.NET Core Web API demo deployed on Linux."
    });
});

// Use Sqlite for a real, file-backed database by default. Falls back to
// an in-memory provider when RUN_WITH_INMEMORY_DB=true (handy for quick demos / CI).
var useInMemory = builder.Configuration.GetValue<bool>("RUN_WITH_INMEMORY_DB");
var connectionString = builder.Configuration.GetConnectionString("Default") ?? "Data Source=app.db";

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (useInMemory)
    {
        options.UseInMemoryDatabase("TasksDb");
    }
    else
    {
        options.UseSqlite(connectionString);
    }
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("Default", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

builder.Services.AddHealthChecks();

var app = builder.Build();

// ---- Ensure database exists / migrated on startup ------------------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// ---- Middleware pipeline ---------------------------------------------
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("Default");

app.MapHealthChecks("/health");

app.MapGet("/", () => Results.Ok(new
{
    service = "RestApi",
    status = "running",
    docs = "/swagger"
}));

app.MapGroup("/api/tasks")
    .WithTags("Tasks")
    .MapTaskEndpoints();

app.Run();

// Exposed for WebApplicationFactory-based integration tests.
public partial class Program { }
