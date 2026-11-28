using BallastLane.Domain.Tasks;
using BallastLane.Domain.Common;

namespace BallastLane.Tests.Domain;

public class TaskItemTests
{
    [Fact]
    public void Create_sets_identifier_owner_fields_and_initial_status()
    {
        var owner = Guid.NewGuid();
        var dueDate = new DateOnly(2026, 12, 15);
        var task = TaskItem.Create(owner, "  Prepare demo  ", "  Walk through the API  ", dueDate);

        Assert.NotEqual(Guid.Empty, task.Id);
        Assert.Equal(owner, task.UserId);
        Assert.Equal("Prepare demo", task.Title);
        Assert.Equal("Walk through the API", task.Description);
        Assert.Equal(dueDate, task.DueDate);
        Assert.Equal(TaskItemStatus.ToDo, task.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_rejects_missing_title(string? title)
        => Assert.Throws<DomainValidationException>(() =>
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
        task.Update("Review", "Review test output", new DateOnly(2026, 12, 16), TaskItemStatus.Done);
        Assert.Equal(originalId, task.Id);
        Assert.Equal(originalOwner, task.UserId);
        Assert.Equal("Review", task.Title);
        Assert.Equal("Review test output", task.Description);
        Assert.Equal(TaskItemStatus.Done, task.Status);
        Assert.Equal(new DateOnly(2026, 12, 16), task.DueDate);
    }

    [Fact]
    public void Update_rejects_invalid_status_without_partial_mutation()
    {
        var task = TaskItem.Create(Guid.NewGuid(), "Demo", "Original", new DateOnly(2026, 12, 15));
        Assert.Throws<DomainValidationException>(() =>
            task.Update("Changed", "Changed", new DateOnly(2026, 12, 16), (TaskItemStatus)99));
        Assert.Equal("Demo", task.Title);
        Assert.Equal("Original", task.Description);
        Assert.Equal(TaskItemStatus.ToDo, task.Status);
    }

    [Fact]
    public void Create_rejects_fields_above_documented_limits()
    {
        Assert.Throws<DomainValidationException>(() =>
            TaskItem.Create(Guid.NewGuid(), new string('a', 201), "", new DateOnly(2026, 12, 15)));
        Assert.Throws<DomainValidationException>(() =>
            TaskItem.Create(Guid.NewGuid(), "Demo", new string('a', 2001), new DateOnly(2026, 12, 15)));
    }

    [Fact]
    public void Validation_reports_all_invalid_fields()
    {
        var task = TaskItem.Create(Guid.NewGuid(), "Demo", "Original", new DateOnly(2026, 12, 15));
        var error = Assert.Throws<DomainValidationException>(() =>
            task.Update(" ", null!, new DateOnly(2026, 12, 16), (TaskItemStatus)99));
        Assert.Contains("title", error.Errors.Keys);
        Assert.Contains("description", error.Errors.Keys);
        Assert.Contains("status", error.Errors.Keys);
        Assert.Equal("Demo", task.Title);
    }


    [Fact]
    public void Create_rejects_the_default_due_date_with_a_field_error()
    {
        var error = Assert.Throws<DomainValidationException>(() =>
            TaskItem.Create(Guid.NewGuid(), "Demo", "", default));
        Assert.Equal("dueDate", Assert.Single(error.Errors).Key);
    }

    [Fact]
    public void Invalid_due_date_does_not_partially_update_the_task()
    {
        var dueDate = new DateOnly(2026, 12, 15);
        var task = TaskItem.Create(Guid.NewGuid(), "Original", "Description", dueDate);
        Assert.Throws<DomainValidationException>(() => task.Update("Changed", "Changed", default, TaskItemStatus.Done));
        Assert.Equal("Original", task.Title);
        Assert.Equal("Description", task.Description);
        Assert.Equal(TaskItemStatus.ToDo, task.Status);
        Assert.Equal(dueDate, task.DueDate);
    }

    [Fact]
    public void Create_allows_overdue_tasks()
    {
        var task = TaskItem.Create(Guid.NewGuid(), "Overdue", "", new DateOnly(2020, 1, 1));
        Assert.Equal(new DateOnly(2020, 1, 1), task.DueDate);
    }
}
