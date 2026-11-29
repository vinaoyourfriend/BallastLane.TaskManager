namespace BallastLane.Application.Tasks;

public sealed class DeleteTask(ITaskRepository repository)
{
    public async Task<bool> ExecuteAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        var task = await repository.GetAsync(id, userId, cancellationToken);
        if (task is null) return false;
        repository.Remove(task);
        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (TaskNoLongerExistsException)
        {
            return false;
        }
        return true;
    }
}
