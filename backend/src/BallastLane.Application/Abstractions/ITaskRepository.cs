using BallastLane.Application.DTOs;
using BallastLane.Domain.Entities;

namespace BallastLane.Application.Abstractions;

public interface ITaskRepository
{
    Task<IReadOnlyList<TaskItem>> GetByUserIdAsync(Guid userId, TaskItemStatus? statusFilter, CancellationToken ct = default);
    Task<TaskItem?> GetByIdAndUserIdAsync(Guid id, Guid userId, CancellationToken ct = default);
    Task CreateAsync(TaskItem task, CancellationToken ct = default);
    Task<bool> UpdateAsync(TaskItem task, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, Guid userId, CancellationToken ct = default);
    Task<PublicStatsCounts> GetPublicStatsCountsAsync(CancellationToken ct = default);
}
