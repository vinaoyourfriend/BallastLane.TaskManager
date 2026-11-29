using BallastLane.Application.Tasks;
using BallastLane.Domain.Common;
using BallastLane.Domain.Tasks;

namespace BallastLane.Tests.Application;

public class TaskUseCaseTests
{
    private readonly Guid owner = Guid.NewGuid();
    private readonly DateOnly dueDate = new(2026, 12, 15);

    [Fact]
    public async Task List_and_get_forward_owner_identifiers_and_cancellation()
    {
        var task = TaskItem.Create(owner, "Demo", "", dueDate);
        var repository = new RecordingTaskRepository { Found = task, Items = [task] };
        using var source = new CancellationTokenSource();
        Assert.Same(task, Assert.Single(await new ListTasks(repository).ExecuteAsync(owner, source.Token)));
        Assert.Equal(owner, repository.LastOwner);
        Assert.Same(task, await new GetTask(repository).ExecuteAsync(task.Id, owner, source.Token));
        Assert.Equal(task.Id, repository.LastId);
        Assert.Equal(owner, repository.LastOwner);
        Assert.Equal(source.Token, repository.LastToken);
        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public async Task Missing_get_returns_null()
        => Assert.Null(await new GetTask(new RecordingTaskRepository()).ExecuteAsync(Guid.NewGuid(), owner));

    [Fact]
    public async Task Update_stages_changes_and_commits_once()
    {
        var task = TaskItem.Create(owner, "Demo", "", dueDate);
        var repository = new RecordingTaskRepository { Found = task };
        var found = await new UpdateTask(repository).ExecuteAsync(task.Id, owner,
            new("Updated", "Description", dueDate, TaskItemStatus.Done));
        Assert.True(found);
        Assert.Equal(task.Id, repository.LastId);
        Assert.Equal(owner, repository.LastOwner);
        Assert.Same(task, repository.Updated);
        Assert.Equal(TaskItemStatus.Done, task.Status);
        Assert.Equal("Updated", task.Title);
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public async Task Invalid_update_does_not_stage_or_commit()
    {
        var task = TaskItem.Create(owner, "Original", "", dueDate);
        var repository = new RecordingTaskRepository { Found = task };
        await Assert.ThrowsAsync<DomainValidationException>(() => new UpdateTask(repository)
            .ExecuteAsync(task.Id, owner, new(" ", "", dueDate, TaskItemStatus.Done)));
        Assert.Equal("Original", task.Title);
        Assert.Null(repository.Updated);
        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public async Task Missing_update_and_delete_do_not_commit()
    {
        var repository = new RecordingTaskRepository();
        Assert.False(await new UpdateTask(repository).ExecuteAsync(Guid.NewGuid(), owner,
            new("Updated", "", dueDate, TaskItemStatus.ToDo)));
        Assert.False(await new DeleteTask(repository).ExecuteAsync(Guid.NewGuid(), owner));
        Assert.Null(repository.Updated);
        Assert.Null(repository.Removed);
        Assert.Equal(owner, repository.LastOwner);
        Assert.Equal(0, repository.SaveCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Save_reports_a_task_deleted_after_loading_as_not_found(bool deleting)
    {
        var task = TaskItem.Create(owner, "Original", "", dueDate);
        using var source = new CancellationTokenSource();
        var repository = new RecordingTaskRepository
        {
            Found = task,
            SaveException = new TaskNoLongerExistsException(new InvalidOperationException("Simulated missing row."))
        };

        var found = deleting
            ? await new DeleteTask(repository).ExecuteAsync(task.Id, owner, source.Token)
            : await new UpdateTask(repository).ExecuteAsync(task.Id, owner,
                new("Updated", "Description", dueDate, TaskItemStatus.Done), source.Token);

        Assert.False(found);
        Assert.Same(task, deleting ? repository.Removed : repository.Updated);
        Assert.Equal(1, repository.SaveCount);
        Assert.Equal(source.Token, repository.LastToken);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Unrelated_save_failure_still_propagates(bool deleting)
    {
        var task = TaskItem.Create(owner, "Original", "", dueDate);
        var failure = new InvalidOperationException("Unrelated storage failure.");
        var repository = new RecordingTaskRepository { Found = task, SaveException = failure };

        var error = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            if (deleting)
                await new DeleteTask(repository).ExecuteAsync(task.Id, owner);
            else
                await new UpdateTask(repository).ExecuteAsync(task.Id, owner,
                    new("Updated", "Description", dueDate, TaskItemStatus.Done));
        });

        Assert.Same(failure, error);
        Assert.Same(task, deleting ? repository.Removed : repository.Updated);
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public async Task Delete_stages_removal_and_commits_once()
    {
        var task = TaskItem.Create(owner, "Demo", "", dueDate);
        var repository = new RecordingTaskRepository { Found = task };
        Assert.True(await new DeleteTask(repository).ExecuteAsync(task.Id, owner));
        Assert.Equal(task.Id, repository.LastId);
        Assert.Equal(owner, repository.LastOwner);
        Assert.Same(task, repository.Removed);
        Assert.Equal(1, repository.SaveCount);
    }
}
