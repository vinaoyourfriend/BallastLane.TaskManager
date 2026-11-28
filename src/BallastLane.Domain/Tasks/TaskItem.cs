using BallastLane.Domain.Common;

namespace BallastLane.Domain.Tasks;

public sealed class TaskItem
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public TaskItemStatus Status { get; private set; }
    public DateOnly DueDate { get; private set; }

    private TaskItem() { }

    public static TaskItem Create(Guid userId, string title, string description, DateOnly dueDate,
        TaskItemStatus status = TaskItemStatus.ToDo)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("A user is required.", nameof(userId));
        var item = new TaskItem { Id = Guid.NewGuid(), UserId = userId };
        item.Update(title, description, dueDate, status);
        return item;
    }

    public void Update(string title, string description, DateOnly dueDate, TaskItemStatus status)
    {
        var errors = new Dictionary<string, string[]>();
        var normalizedTitle = title?.Trim() ?? "";
        var normalizedDescription = description?.Trim() ?? "";
        if (normalizedTitle.Length is 0 or > 200)
            errors["title"] = ["Title is required and must have at most 200 characters."];
        if (description is null || normalizedDescription.Length > 2000)
            errors["description"] = ["Description must be provided and have at most 2000 characters."];
        if (!Enum.IsDefined(status))
            errors["status"] = ["Status must be ToDo, InProgress, or Done."];
        if (dueDate == default)
            errors["dueDate"] = ["Due date must be a non-default calendar date."];
        if (errors.Count > 0)
            throw new DomainValidationException(errors);

        Title = normalizedTitle;
        Description = normalizedDescription;
        Status = status;
        DueDate = dueDate;
    }
}
