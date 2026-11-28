using BallastLane.Api.Contracts;
using BallastLane.Api.Security;
using BallastLane.Application.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BallastLane.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tasks")]
[Tags("Tasks")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TasksController(CreateTask create, ListTasks list, GetTask get,
    UpdateTask update, DeleteTask delete) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TaskResponse>>> List(CancellationToken cancellationToken)
        => Ok((await list.ExecuteAsync(CurrentUser.GetId(User), cancellationToken)).Select(TaskResponse.From).ToArray());

    [HttpGet("{id}")]
    public async Task<ActionResult<TaskResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty) return InvalidId();
        var task = await get.ExecuteAsync(id, CurrentUser.GetId(User), cancellationToken);
        return task is null ? NotFound() : Ok(TaskResponse.From(task));
    }

    [HttpPost]
    [ProducesResponseType(typeof(TaskResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TaskResponse>> Create(TaskWriteRequest request, CancellationToken cancellationToken)
    {
        var task = await create.ExecuteAsync(CurrentUser.GetId(User),
            new(request.Title!, request.Description ?? "", request.DueDate!.Value, request.Status!.Value),
            cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = task.Id }, TaskResponse.From(task));
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(Guid id, TaskWriteRequest request, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty) return InvalidId();
        var found = await update.ExecuteAsync(id, CurrentUser.GetId(User),
            new(request.Title!, request.Description ?? "", request.Status!.Value, request.DueDate!.Value),
            cancellationToken);
        return found ? NoContent() : NotFound();
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty) return InvalidId();
        return await delete.ExecuteAsync(id, CurrentUser.GetId(User), cancellationToken) ? NoContent() : NotFound();
    }

    private ActionResult InvalidId()
        => BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]>
        {
            ["id"] = ["A non-empty task identifier is required."]
        }) { Status = StatusCodes.Status400BadRequest });
}
