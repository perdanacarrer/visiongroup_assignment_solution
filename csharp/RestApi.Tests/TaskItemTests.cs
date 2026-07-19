using Microsoft.EntityFrameworkCore;
using RestApi.Data;
using RestApi.Models;
using Xunit;

namespace RestApi.Tests;

public class TaskItemTests
{
    private static AppDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task CanAddAndRetrieveTask()
    {
        await using var db = CreateContext(nameof(CanAddAndRetrieveTask));

        var task = new TaskItem { Title = "Write tests", Description = "Cover the basics" };
        db.Tasks.Add(task);
        await db.SaveChangesAsync();

        var found = await db.Tasks.FirstOrDefaultAsync(t => t.Title == "Write tests");

        Assert.NotNull(found);
        Assert.False(found!.IsCompleted);
        Assert.Null(found.CompletedAt);
    }

    [Fact]
    public async Task DeletingTaskRemovesItFromStore()
    {
        await using var db = CreateContext(nameof(DeletingTaskRemovesItFromStore));

        var task = new TaskItem { Title = "Temporary task" };
        db.Tasks.Add(task);
        await db.SaveChangesAsync();

        db.Tasks.Remove(task);
        await db.SaveChangesAsync();

        var count = await db.Tasks.CountAsync(t => t.Title == "Temporary task");
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task FilteringByCompletionStatusReturnsOnlyMatchingTasks()
    {
        await using var db = CreateContext(nameof(FilteringByCompletionStatusReturnsOnlyMatchingTasks));

        db.Tasks.AddRange(
            new TaskItem { Title = "Done", IsCompleted = true },
            new TaskItem { Title = "Not done", IsCompleted = false }
        );
        await db.SaveChangesAsync();

        var completed = await db.Tasks.Where(t => t.IsCompleted).ToListAsync();

        Assert.Single(completed);
        Assert.Equal("Done", completed[0].Title);
    }
}
