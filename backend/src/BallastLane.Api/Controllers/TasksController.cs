using BallastLane.Api.Contracts;
using BallastLane.Application.DTOs;
using BallastLane.Application.Services;
using BallastLane.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BallastLane.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tasks")]
[Produces("application/json")]
public sealed class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService)
    {
        _taskService = taskService;
    }

    [AllowAnonymous]
    [HttpGet("public-stats")]
    public async Task<IActionResult> GetPublicStats(CancellationToken ct)
    {
        var stats = await _taskService.GetPublicStatsAsync(ct);
        return Ok(stats);
    }

    [HttpGet]
    public async Task<IActionResult> GetTasks([FromQuery] string? status, CancellationToken ct)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Error.Unauthorized().ToActionResult();
        }

        var result = await _taskService.GetUserTasksAsync(userId, status, ct);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.Error!.ToActionResult();
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetTaskById([FromRoute] string id, CancellationToken ct)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Error.Unauthorized().ToActionResult();
        }

        if (!Guid.TryParse(id, out var taskId))
        {
            return Error.NotFound("Task was not found.").ToActionResult();
        }

        var result = await _taskService.GetUserTaskByIdAsync(userId, taskId, ct);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.Error!.ToActionResult();
    }

    [HttpPost]
    public async Task<IActionResult> CreateTask([FromBody] SaveTaskRequestDto? request, CancellationToken ct)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Error.Unauthorized().ToActionResult();
        }

        var result = await _taskService.CreateTaskAsync(userId, request, ct);
        return result.IsSuccess
            ? Created($"/api/tasks/{result.Value.Id}", result.Value)
            : result.Error!.ToActionResult();
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTask(
        [FromRoute] string id,
        [FromBody] SaveTaskRequestDto? request,
        CancellationToken ct)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Error.Unauthorized().ToActionResult();
        }

        if (!Guid.TryParse(id, out var taskId))
        {
            return Error.NotFound("Task was not found.").ToActionResult();
        }

        var result = await _taskService.UpdateTaskAsync(userId, taskId, request, ct);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.Error!.ToActionResult();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTask([FromRoute] string id, CancellationToken ct)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Error.Unauthorized().ToActionResult();
        }

        if (!Guid.TryParse(id, out var taskId))
        {
            return Error.NotFound("Task was not found.").ToActionResult();
        }

        var result = await _taskService.DeleteTaskAsync(userId, taskId, ct);
        return result.IsSuccess
            ? NoContent()
            : result.Error!.ToActionResult();
    }
}
