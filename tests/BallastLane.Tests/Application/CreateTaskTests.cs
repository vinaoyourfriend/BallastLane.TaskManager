using BallastLane.Application.Tasks;
using BallastLane.Domain.Common;

namespace BallastLane.Tests.Application;

public class CreateTaskTests
{
    [Fact]
    public async Task Valid_request_is_saved_for_the_supplied_user()
    {
        var repository = new RecordingTaskRepository();
        var owner = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        var task = await new CreateTask(repository).ExecuteAsync(owner,
            new("Demo", "Prepare", new DateOnly(2026, 12, 15)), cancellation.Token);
        Assert.Same(task, repository.Added);
        Assert.Equal(owner, task.UserId);
        Assert.Equal(1, repository.SaveCount);
        Assert.Equal(cancellation.Token, repository.LastToken);
    }

    [Fact]
    public async Task Invalid_request_does_not_write_to_storage()
    {
        var repository = new RecordingTaskRepository();
        await Assert.ThrowsAsync<DomainValidationException>(() => new CreateTask(repository)
            .ExecuteAsync(Guid.NewGuid(), new(" ", "", new DateOnly(2026, 12, 15))));
        Assert.Null(repository.Added);
        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public async Task Cancellation_does_not_commit_a_task()
    {
        var repository = new RecordingTaskRepository();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => new CreateTask(repository)
            .ExecuteAsync(Guid.NewGuid(), new("Demo", "", new DateOnly(2026, 12, 15)), cancellation.Token));
        Assert.Null(repository.Added);
        Assert.Equal(0, repository.SaveCount);
    }
}
