using BallastLane.Application.Abstractions;
using BallastLane.Application.DTOs;
using BallastLane.Application.Validation;
using BallastLane.Domain.Common;
using BallastLane.Domain.Entities;

namespace BallastLane.Application.Services;

public sealed class TaskService : ITaskService
{
    private readonly ITaskRepository _taskRepository;
    private readonly IClock _clock;

    public TaskService(ITaskRepository taskRepository, IClock clock)
    {
        _taskRepository = taskRepository;
        _clock = clock;
    }

    public async Task<PublicStatsDto> GetPublicStatsAsync(CancellationToken ct = default)
    {
        var counts = await _taskRepository.GetPublicStatsCountsAsync(ct);
        return new PublicStatsDto(
            counts.TotalUsers,
            counts.TotalTasks,
            counts.CompletedTasks,
            DtoMappings.FormatUtcTimestamp(_clock.UtcNow));
    }

    public async Task<Result<IReadOnlyList<TaskItemDto>>> GetUserTasksAsync(
        Guid userId,
        string? statusFilter,
        CancellationToken ct = default)
    {
        var statusValidation = TaskValidator.ValidateOptionalStatusFilter(statusFilter);
        if (statusValidation.IsFailure)
        {
            return Result<IReadOnlyList<TaskItemDto>>.Failure(statusValidation.Error!);
        }

        var items = await _taskRepository.GetByUserIdAsync(userId, statusValidation.Value, ct);
        var dtos = items.Select(item => item.ToDto()).ToArray();
        return Result<IReadOnlyList<TaskItemDto>>.Success(dtos);
    }

    public async Task<Result<TaskItemDto>> GetUserTaskByIdAsync(
        Guid userId,
        Guid taskId,
        CancellationToken ct = default)
    {
        var item = await _taskRepository.GetByIdAndUserIdAsync(taskId, userId, ct);
        if (item is null)
        {
            return Result<TaskItemDto>.Failure(Error.NotFound("Task was not found."));
        }

        return Result<TaskItemDto>.Success(item.ToDto());
    }

    public async Task<Result<TaskItemDto>> CreateTaskAsync(
        Guid userId,
        SaveTaskRequestDto? request,
        CancellationToken ct = default)
    {
        var validation = TaskValidator.ValidateSaveTask(request);
        if (validation.IsFailure)
        {
            return Result<TaskItemDto>.Failure(validation.Error!);
        }

        var input = validation.Value;
        var now = _clock.UtcNow;
        var item = new TaskItem
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = input.Title,
            Description = input.Description,
            Status = input.Status,
            DueDate = input.DueDate,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        await _taskRepository.CreateAsync(item, ct);
        return Result<TaskItemDto>.Success(item.ToDto());
    }

    public async Task<Result<TaskItemDto>> UpdateTaskAsync(
        Guid userId,
        Guid taskId,
        SaveTaskRequestDto? request,
        CancellationToken ct = default)
    {
        var validation = TaskValidator.ValidateSaveTask(request);
        if (validation.IsFailure)
        {
            return Result<TaskItemDto>.Failure(validation.Error!);
        }

        var existing = await _taskRepository.GetByIdAndUserIdAsync(taskId, userId, ct);
        if (existing is null)
        {
            return Result<TaskItemDto>.Failure(Error.NotFound("Task was not found."));
        }

        var input = validation.Value;
        existing.Title = input.Title;
        existing.Description = input.Description;
        existing.Status = input.Status;
        existing.DueDate = input.DueDate;
        existing.UpdatedAtUtc = _clock.UtcNow;

        var updated = await _taskRepository.UpdateAsync(existing, ct);
        if (!updated)
        {
            return Result<TaskItemDto>.Failure(Error.NotFound("Task was not found."));
        }

        return Result<TaskItemDto>.Success(existing.ToDto());
    }

    public async Task<Result> DeleteTaskAsync(
        Guid userId,
        Guid taskId,
        CancellationToken ct = default)
    {
        var deleted = await _taskRepository.DeleteAsync(taskId, userId, ct);
        if (!deleted)
        {
            return Result.Failure(Error.NotFound("Task was not found."));
        }

        return Result.Success();
    }
}
