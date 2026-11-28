using BallastLane.Application.Tasks;
using BallastLane.Domain.Tasks;
using BallastLane.Domain.Common;

namespace BallastLane.Tests.Application;

public class CreateTaskTests
{
    [Fact]
    public async Task Valid_request_is_saved_for_the_supplied_user()
    {
        var repository = new RecordingRepository();
        var owner = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        var task = await new CreateTask(repository).ExecuteAsync(owner,
            new("Demo", "Prepare", new DateOnly(2026, 12, 15)), cancellation.Token);
        Assert.Same(task, repository.Added);
        Assert.Equal(owner, task.UserId);
        Assert.True(repository.Saved);
        Assert.Equal(cancellation.Token, repository.LastToken);
    }

    [Fact]
    public async Task Invalid_request_does_not_write_to_storage()
    {
        var repository = new RecordingRepository();
        await Assert.ThrowsAsync<DomainValidationException>(() => new CreateTask(repository)
            .ExecuteAsync(Guid.NewGuid(), new(" ", "", new DateOnly(2026, 12, 15))));
        Assert.Null(repository.Added);
        Assert.False(repository.Saved);
    }

    private sealed class RecordingRepository : ITaskRepository
    {
        public TaskItem? Added { get; private set; }
        public bool Saved { get; private set; }
        public CancellationToken LastToken { get; private set; }
        public Task AddAsync(TaskItem task, CancellationToken cancellationToken = default)
        {
            Added = task;
            LastToken = cancellationToken;
            return Task.CompletedTask;
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            Saved = true;
            LastToken = cancellationToken;
            return Task.CompletedTask;
        }
        public Task<IReadOnlyList<TaskItem>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<TaskItem?> GetAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<bool> DeleteAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
