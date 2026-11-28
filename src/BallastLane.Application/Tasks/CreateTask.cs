using BallastLane.Domain.Tasks;

namespace BallastLane.Application.Tasks;

public sealed record CreateTaskRequest(string Title, string Description, DateOnly DueDate,
    TaskItemStatus Status = TaskItemStatus.ToDo);

public sealed class CreateTask(ITaskRepository repository)
{
    // The future HTTP adapter must supply userId from authenticated claims, never request JSON.
    public async Task<TaskItem> ExecuteAsync(Guid userId, CreateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var task = TaskItem.Create(userId, request.Title, request.Description, request.DueDate, request.Status);
        await repository.AddAsync(task, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return task;
    }
}
