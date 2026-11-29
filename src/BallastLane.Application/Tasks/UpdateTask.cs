using BallastLane.Domain.Tasks;

namespace BallastLane.Application.Tasks;

public sealed record UpdateTaskRequest(string Title, string Description, DateOnly DueDate, TaskItemStatus Status);

public sealed class UpdateTask(ITaskRepository repository)
{
    public async Task<bool> ExecuteAsync(Guid id, Guid userId, UpdateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var task = await repository.GetAsync(id, userId, cancellationToken);
        if (task is null) return false;
        task.Update(request.Title, request.Description, request.DueDate, request.Status);
        repository.Update(task);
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
