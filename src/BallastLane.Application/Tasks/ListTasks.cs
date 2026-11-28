using BallastLane.Domain.Tasks;
namespace BallastLane.Application.Tasks;
public sealed class ListTasks(ITaskRepository repository)
{
    public Task<IReadOnlyList<TaskItem>> ExecuteAsync(Guid userId, CancellationToken cancellationToken = default)
        { _ = repository; throw new NotImplementedException(); }
}
