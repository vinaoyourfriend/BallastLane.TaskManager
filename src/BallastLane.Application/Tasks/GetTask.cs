using BallastLane.Domain.Tasks;
namespace BallastLane.Application.Tasks;
public sealed class GetTask(ITaskRepository repository)
{
    public Task<TaskItem?> ExecuteAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
        { _ = repository; throw new NotImplementedException(); }
}
