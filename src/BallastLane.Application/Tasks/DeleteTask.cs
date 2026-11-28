namespace BallastLane.Application.Tasks;
public sealed class DeleteTask(ITaskRepository repository)
{
    public Task<bool> ExecuteAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
        { _ = repository; throw new NotImplementedException(); }
}
