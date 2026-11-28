namespace BallastLane.Application.Tasks;

public sealed class DeleteTask(ITaskRepository repository)
{
    public async Task<bool> ExecuteAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        var task = await repository.GetAsync(id, userId, cancellationToken);
        if (task is null) return false;
        repository.Remove(task);
        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }
}
