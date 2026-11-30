using BallastLane.Application.DTOs;
using BallastLane.Domain.Common;

namespace BallastLane.Application.Services;

public interface ITaskService
{
    Task<PublicStatsDto> GetPublicStatsAsync(CancellationToken ct = default);
    Task<Result<IReadOnlyList<TaskItemDto>>> GetUserTasksAsync(Guid userId, string? statusFilter, CancellationToken ct = default);
    Task<Result<TaskItemDto>> GetUserTaskByIdAsync(Guid userId, Guid taskId, CancellationToken ct = default);
    Task<Result<TaskItemDto>> CreateTaskAsync(Guid userId, SaveTaskRequestDto? request, CancellationToken ct = default);
    Task<Result<TaskItemDto>> UpdateTaskAsync(Guid userId, Guid taskId, SaveTaskRequestDto? request, CancellationToken ct = default);
    Task<Result> DeleteTaskAsync(Guid userId, Guid taskId, CancellationToken ct = default);
}
