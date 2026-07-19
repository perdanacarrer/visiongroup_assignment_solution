using System.ComponentModel.DataAnnotations;

namespace RestApi.Models;

/// <summary>
/// A single to-do / task record. Kept intentionally simple for the demo domain.
/// </summary>
public class TaskItem
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    public bool IsCompleted { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? CompletedAt { get; set; }
}

/// <summary>Payload accepted when creating a task. Never trust the client for Id / CreatedAt.</summary>
public record CreateTaskRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(1000)] string? Description);

/// <summary>Payload accepted when updating a task.</summary>
public record UpdateTaskRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(1000)] string? Description,
    bool IsCompleted);
