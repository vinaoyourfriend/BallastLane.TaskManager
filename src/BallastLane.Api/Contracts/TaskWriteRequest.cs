using System.ComponentModel.DataAnnotations;
using BallastLane.Domain.Tasks;

namespace BallastLane.Api.Contracts;

public sealed class TaskWriteRequest
{
    [Required]
    public string? Title { get; init; }
    public string? Description { get; init; }
    [Required]
    public TaskItemStatus? Status { get; init; }
    [Required]
    public DateOnly? DueDate { get; init; }
}
