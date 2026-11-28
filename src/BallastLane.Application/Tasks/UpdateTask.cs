using BallastLane.Domain.Tasks;
namespace BallastLane.Application.Tasks;
public sealed record UpdateTaskRequest(string Title, string Description, TaskItemStatus Status, DateOnly DueDate);
public sealed class UpdateTask(ITaskRepository repository)
{
    public Task<bool> ExecuteAsync(Guid id, Guid userId, UpdateTaskRequest request,
        CancellationToken cancellationToken = default) { _ = repository; throw new NotImplementedException(); }
}
