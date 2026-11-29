using BallastLane.Application.Tasks;
using BallastLane.Domain.Tasks;
using BallastLane.Infrastructure.Identity;
using BallastLane.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Tests.Infrastructure;

public class TaskRepositoryTests : IAsyncLifetime
{
    private readonly SqliteConnection connection = new("Data Source=:memory:;Foreign Keys=True");
    private AppDbContext database = null!;
    private readonly Guid owner = Guid.NewGuid();
    private readonly Guid otherOwner = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();
        database = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await database.Database.EnsureCreatedAsync();
        database.Users.AddRange(
            new AppUser { Id = owner, UserName = "owner@example.test", Email = "owner@example.test" },
            new AppUser { Id = otherOwner, UserName = "other@example.test", Email = "other@example.test" });
        await database.SaveChangesAsync();
    }

    [Fact]
    public async Task Crud_persists_all_fields_and_deletes_the_record()
    {
        var repository = new TaskRepository(database);
        var task = TaskItem.Create(owner, "Demo", "Initial", new DateOnly(2026, 12, 15));
        await repository.AddAsync(task);
        await repository.SaveChangesAsync();
        database.ChangeTracker.Clear();
        var loaded = await repository.GetAsync(task.Id, owner);
        Assert.NotNull(loaded);
        Assert.Equal("Demo", loaded.Title);
        Assert.Equal(owner, loaded.UserId);
        Assert.Equal("Initial", loaded.Description);
        Assert.Equal(TaskItemStatus.ToDo, loaded.Status);
        Assert.Equal(new DateOnly(2026, 12, 15), loaded.DueDate);
        loaded.Update("Reviewed", "Updated", new DateOnly(2026, 12, 16), TaskItemStatus.Done);
        repository.Update(loaded);
        await repository.SaveChangesAsync();
        database.ChangeTracker.Clear();
        var updated = await repository.GetAsync(task.Id, owner);
        Assert.NotNull(updated);
        Assert.Equal("Reviewed", updated.Title);
        Assert.Equal("Updated", updated.Description);
        Assert.Equal(TaskItemStatus.Done, updated.Status);
        Assert.Equal(new DateOnly(2026, 12, 16), updated.DueDate);
        repository.Remove(updated);
        await repository.SaveChangesAsync();
        Assert.Null(await repository.GetAsync(task.Id, owner));
    }

    [Fact]
    public async Task Another_user_cannot_read_list_or_delete_the_owners_task()
    {
        var repository = new TaskRepository(database);
        var task = TaskItem.Create(owner, "Private task", "", new DateOnly(2026, 12, 15));
        await repository.AddAsync(task);
        await repository.SaveChangesAsync();
        Assert.Null(await repository.GetAsync(task.Id, otherOwner));
        Assert.Empty(await repository.ListAsync(otherOwner));
        Assert.Single(await repository.ListAsync(owner));
    }

    [Fact]
    public async Task Storage_rejects_tasks_without_a_persisted_user()
    {
        var repository = new TaskRepository(database);
        await repository.AddAsync(TaskItem.Create(Guid.NewGuid(), "Orphan", "", new DateOnly(2026, 12, 15)));
        await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync());
    }


    [Fact]
    public async Task Mutations_are_not_persisted_until_the_application_commits()
    {
        var repository = new TaskRepository(database);
        var task = TaskItem.Create(owner, "Original", "", new DateOnly(2026, 12, 15));
        await using var observer = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection).Options);
        await repository.AddAsync(task);
        Assert.False(await observer.Tasks.AnyAsync());
        await repository.SaveChangesAsync();
        task.Update("Changed", "", task.DueDate, TaskItemStatus.Done);
        repository.Update(task);
        Assert.Equal("Original", (await observer.Tasks.AsNoTracking().SingleAsync()).Title);
        await repository.SaveChangesAsync();
        Assert.Equal("Changed", (await observer.Tasks.AsNoTracking().SingleAsync()).Title);
        repository.Remove(task);
        Assert.True(await observer.Tasks.AnyAsync());
        await repository.SaveChangesAsync();
        Assert.False(await observer.Tasks.AnyAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Save_reports_a_task_deleted_after_loading(bool deleting)
    {
        var repository = new TaskRepository(database);
        var task = TaskItem.Create(owner, "Original", "Before interference", new DateOnly(2026, 12, 15));
        await repository.AddAsync(task);
        await repository.SaveChangesAsync();
        database.ChangeTracker.Clear();
        var loaded = await repository.GetAsync(task.Id, owner);
        Assert.NotNull(loaded);

        await using (var other = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection).Options))
        {
            var removed = await other.Tasks.SingleAsync(item => item.Id == loaded.Id);
            other.Tasks.Remove(removed);
            await other.SaveChangesAsync();
        }

        if (deleting)
            repository.Remove(loaded);
        else
        {
            loaded.Update("Updated", "After interference", loaded.DueDate, TaskItemStatus.Done);
            repository.Update(loaded);
        }

        var error = await Assert.ThrowsAsync<TaskNoLongerExistsException>(() => repository.SaveChangesAsync());
        var original = Assert.IsType<DbUpdateConcurrencyException>(error.InnerException);
        var entry = Assert.Single(original.Entries);
        Assert.Same(loaded, entry.Entity);
        Assert.Equal(deleting ? EntityState.Deleted : EntityState.Modified, entry.State);
        Assert.False(await database.Tasks.AsNoTracking().AnyAsync(item => item.Id == loaded.Id));
    }

    public async Task DisposeAsync()
    {
        await database.DisposeAsync();
        await connection.DisposeAsync();
    }
}
