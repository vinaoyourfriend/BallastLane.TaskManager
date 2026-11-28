using BallastLane.Domain.Tasks;

namespace BallastLane.Api.Contracts;

public sealed record TaskResponse(Guid Id, string Title, string Description, TaskItemStatus Status, DateOnly DueDate)
{
    public static TaskResponse From(TaskItem task)
        => new(task.Id, task.Title, task.Description, task.Status, task.DueDate);
}
