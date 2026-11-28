using System.ComponentModel.DataAnnotations;
using BallastLane.Domain.Tasks;

namespace BallastLane.Api.Contracts;

public sealed class TaskWriteRequest
{
    [Required(ErrorMessage = "Title is required.")]
    public string? Title { get; init; }
    public string? Description { get; init; }
    [Required(ErrorMessage = "Status is required.")]
    public TaskItemStatus? Status { get; init; }
    [Required(ErrorMessage = "Due date is required.")]
    public DateOnly? DueDate { get; init; }
}
