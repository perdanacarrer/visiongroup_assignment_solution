using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using RestApi.Data;
using RestApi.Models;

namespace RestApi.Endpoints;

public static class TaskEndpoints
{
    public static RouteGroupBuilder MapTaskEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/", GetAllAsync)
            .WithName("GetTasks")
            .WithSummary("List all tasks, optionally filtered by completion status.")
            .Produces<List<TaskItem>>(StatusCodes.Status200OK);

        group.MapGet("/{id:int}", GetByIdAsync)
            .WithName("GetTaskById")
            .Produces<TaskItem>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateAsync)
            .WithName("CreateTask")
            .Produces<TaskItem>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPut("/{id:int}", UpdateAsync)
            .WithName("UpdateTask")
            .Produces<TaskItem>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        group.MapDelete("/{id:int}", DeleteAsync)
            .WithName("DeleteTask")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<Ok<List<TaskItem>>> GetAllAsync(AppDbContext db, bool? completed)
    {
        var query = db.Tasks.AsNoTracking().AsQueryable();
        if (completed.HasValue)
        {
            query = query.Where(t => t.IsCompleted == completed.Value);
        }

        var tasks = await query.OrderBy(t => t.Id).ToListAsync();
        return TypedResults.Ok(tasks);
    }

    private static async Task<Results<Ok<TaskItem>, NotFound>> GetByIdAsync(int id, AppDbContext db)
    {
        var task = await db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
        return task is null ? TypedResults.NotFound() : TypedResults.Ok(task);
    }

    private static async Task<Results<Created<TaskItem>, ValidationProblem>> CreateAsync(
        CreateTaskRequest request, AppDbContext db)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["Title"] = ["Title is required."]
            });
        }

        var task = new TaskItem
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            IsCompleted = false,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Tasks.Add(task);
        await db.SaveChangesAsync();

        return TypedResults.Created($"/api/tasks/{task.Id}", task);
    }

    private static async Task<Results<Ok<TaskItem>, NotFound, ValidationProblem>> UpdateAsync(
        int id, UpdateTaskRequest request, AppDbContext db)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["Title"] = ["Title is required."]
            });
        }

        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id);
        if (task is null)
        {
            return TypedResults.NotFound();
        }

        task.Title = request.Title.Trim();
        task.Description = request.Description?.Trim();

        if (request.IsCompleted && !task.IsCompleted)
        {
            task.CompletedAt = DateTimeOffset.UtcNow;
        }
        else if (!request.IsCompleted)
        {
            task.CompletedAt = null;
        }

        task.IsCompleted = request.IsCompleted;

        await db.SaveChangesAsync();
        return TypedResults.Ok(task);
    }

    private static async Task<Results<NoContent, NotFound>> DeleteAsync(int id, AppDbContext db)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id);
        if (task is null)
        {
            return TypedResults.NotFound();
        }

        db.Tasks.Remove(task);
        await db.SaveChangesAsync();
        return TypedResults.NoContent();
    }
}
