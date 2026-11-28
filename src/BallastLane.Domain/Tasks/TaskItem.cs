namespace BallastLane.Domain.Tasks;

public enum TaskItemStatus { ToDo, InProgress, Done }

public sealed class TaskItem
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public TaskItemStatus Status { get; private set; }
    public DateOnly DueDate { get; private set; }

    private TaskItem() { }

    public static TaskItem Create(Guid userId, string title, string description, DateOnly dueDate)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("A user is required.", nameof(userId));
        var item = new TaskItem { Id = Guid.NewGuid(), UserId = userId };
        item.Update(title, description, TaskItemStatus.ToDo, dueDate);
        return item;
    }

    public void Update(string title, string description, TaskItemStatus status, DateOnly dueDate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(description);
        var trimmedTitle = title.Trim();
        if (trimmedTitle.Length > 200)
            throw new ArgumentException("Title must have at most 200 characters.", nameof(title));
        if (description.Length > 2000)
            throw new ArgumentException("Description must have at most 2000 characters.", nameof(description));
        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status));
        Title = trimmedTitle;
        Description = description;
        Status = status;
        DueDate = dueDate;
    }
}
