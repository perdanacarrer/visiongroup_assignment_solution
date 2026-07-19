using Microsoft.EntityFrameworkCore;
using RestApi.Models;

namespace RestApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Title).IsRequired().HasMaxLength(200);
            entity.Property(t => t.Description).HasMaxLength(1000);

            // Seed a couple of sample rows so the API is useful immediately after first run.
            entity.HasData(
                new TaskItem
                {
                    Id = 1,
                    Title = "Explore the REST API",
                    Description = "Try the endpoints via Swagger UI at /swagger",
                    IsCompleted = false,
                    CreatedAt = DateTimeOffset.Parse("2026-01-01T00:00:00Z")
                },
                new TaskItem
                {
                    Id = 2,
                    Title = "Deploy to Linux",
                    Description = "Run via dotnet run, systemd, or Docker",
                    IsCompleted = true,
                    CreatedAt = DateTimeOffset.Parse("2026-01-01T00:00:00Z"),
                    CompletedAt = DateTimeOffset.Parse("2026-01-02T00:00:00Z")
                }
            );
        });
    }
}
