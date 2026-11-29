using BallastLane.Application.Tasks;
using BallastLane.Domain.Tasks;

namespace BallastLane.Tests.Application;

internal sealed class RecordingTaskRepository : ITaskRepository
{
    public TaskItem? Found { get; set; }
    public IReadOnlyList<TaskItem> Items { get; set; } = [];
    public TaskItem? Added { get; private set; }
    public TaskItem? Updated { get; private set; }
    public TaskItem? Removed { get; private set; }
    public int SaveCount { get; private set; }
    public Exception? SaveException { get; set; }
    public Guid LastOwner { get; private set; }
    public Guid LastId { get; private set; }
    public CancellationToken LastToken { get; private set; }

    public Task AddAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Added = task;
        LastToken = cancellationToken;
        return Task.CompletedTask;
    }
    public void Update(TaskItem task) => Updated = task;
    public void Remove(TaskItem task) => Removed = task;
    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        SaveCount++;
        LastToken = cancellationToken;
        return SaveException is null ? Task.CompletedTask : Task.FromException(SaveException);
    }
    public Task<IReadOnlyList<TaskItem>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        LastOwner = userId;
        LastToken = cancellationToken;
        return Task.FromResult(Items);
    }
    public Task<TaskItem?> GetAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        LastId = id;
        LastOwner = userId;
        LastToken = cancellationToken;
        return Task.FromResult(Found);
    }
}
