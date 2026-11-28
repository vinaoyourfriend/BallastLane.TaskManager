using BallastLane.Domain.Tasks;

namespace BallastLane.Tests.Domain;

public class TaskItemTests
{
    [Fact]
    public void Create_sets_identifier_owner_fields_and_initial_status()
    {
        var owner = Guid.NewGuid();
        var dueDate = new DateOnly(2026, 12, 15);
        var task = TaskItem.Create(owner, "  Prepare demo  ", "Walk through the API", dueDate);

        Assert.NotEqual(Guid.Empty, task.Id);
        Assert.Equal(owner, task.UserId);
        Assert.Equal("Prepare demo", task.Title);
        Assert.Equal("Walk through the API", task.Description);
        Assert.Equal(dueDate, task.DueDate);
        Assert.Equal(WorkItemStatus.ToDo, task.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_rejects_missing_title(string? title)
        => Assert.ThrowsAny<ArgumentException>(() =>
            TaskItem.Create(Guid.NewGuid(), title!, "", new DateOnly(2026, 12, 15)));

    [Fact]
    public void Create_rejects_empty_owner()
        => Assert.Throws<ArgumentException>(() =>
            TaskItem.Create(Guid.Empty, "Demo", "", new DateOnly(2026, 12, 15)));

    [Fact]
    public void Update_preserves_identity_and_owner()
    {
        var task = TaskItem.Create(Guid.NewGuid(), "Demo", "", new DateOnly(2026, 12, 15));
        var originalId = task.Id;
        var originalOwner = task.UserId;
        task.Update("Review", "Review test output", WorkItemStatus.Done, new DateOnly(2026, 12, 16));
        Assert.Equal(originalId, task.Id);
        Assert.Equal(originalOwner, task.UserId);
        Assert.Equal("Review", task.Title);
        Assert.Equal("Review test output", task.Description);
        Assert.Equal(WorkItemStatus.Done, task.Status);
        Assert.Equal(new DateOnly(2026, 12, 16), task.DueDate);
    }

    [Fact]
    public void Update_rejects_invalid_status_without_partial_mutation()
    {
        var task = TaskItem.Create(Guid.NewGuid(), "Demo", "Original", new DateOnly(2026, 12, 15));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            task.Update("Changed", "Changed", (WorkItemStatus)99, new DateOnly(2026, 12, 16)));
        Assert.Equal("Demo", task.Title);
        Assert.Equal("Original", task.Description);
        Assert.Equal(WorkItemStatus.ToDo, task.Status);
    }

    [Fact]
    public void Create_rejects_fields_above_documented_limits()
    {
        Assert.Throws<ArgumentException>(() =>
            TaskItem.Create(Guid.NewGuid(), new string('a', 201), "", new DateOnly(2026, 12, 15)));
        Assert.Throws<ArgumentException>(() =>
            TaskItem.Create(Guid.NewGuid(), "Demo", new string('a', 2001), new DateOnly(2026, 12, 15)));
    }

    [Fact]
    public void Create_allows_overdue_tasks()
    {
        var task = TaskItem.Create(Guid.NewGuid(), "Overdue", "", new DateOnly(2020, 1, 1));
        Assert.Equal(new DateOnly(2020, 1, 1), task.DueDate);
    }
}
