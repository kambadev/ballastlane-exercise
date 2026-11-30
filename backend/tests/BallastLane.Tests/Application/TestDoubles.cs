using BallastLane.Application.Abstractions;
using BallastLane.Application.DTOs;
using BallastLane.Domain.Common;
using BallastLane.Domain.Entities;

namespace BallastLane.Tests.Application;

public sealed class FakeClock : IClock
{
    public FakeClock(DateTime? initialUtc = null)
    {
        UtcNow = initialUtc ?? new DateTime(2026, 11, 30, 19, 0, 0, DateTimeKind.Utc);
    }

    public DateTime UtcNow { get; set; }
}

public sealed class FakePasswordHasher : IPasswordHasher
{
    public string HashPassword(string password) => $"HASHED::{password}";

    public bool VerifyPassword(string password, string passwordHash) =>
        passwordHash == HashPassword(password);
}

public sealed class FakeTokenProvider : ITokenProvider
{
    private readonly IClock _clock;

    public FakeTokenProvider(IClock clock)
    {
        _clock = clock;
    }

    public TokenResult GenerateToken(User user) =>
        new($"jwt-for-{user.Id}", _clock.UtcNow.AddHours(24));
}

public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly List<User> _users = [];

    public int TotalCount => _users.Count;

    public Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken ct = default) =>
        Task.FromResult(_users.Any(u => string.Equals(u.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase)));

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default) =>
        Task.FromResult(_users.FirstOrDefault(u => string.Equals(u.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase)));

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_users.FirstOrDefault(u => u.Id == id));

    public Task<Result> CreateAsync(User user, CancellationToken ct = default)
    {
        if (_users.Any(u => string.Equals(u.Email, user.Email, StringComparison.OrdinalIgnoreCase)))
        {
            return Task.FromResult(Result.Failure(Error.EmailAlreadyExists()));
        }

        _users.Add(user);
        return Task.FromResult(Result.Success());
    }
}

public sealed class InMemoryTaskRepository : ITaskRepository
{
    private readonly List<TaskItem> _tasks = [];
    public int SimulatedUserCount { get; set; } = 1;

    public Task<IReadOnlyList<TaskItem>> GetByUserIdAsync(
        Guid userId,
        TaskItemStatus? statusFilter,
        CancellationToken ct = default)
    {
        var query = _tasks.Where(t => t.UserId == userId);
        if (statusFilter.HasValue)
        {
            query = query.Where(t => t.Status == statusFilter.Value);
        }

        var ordered = query
            .OrderBy(t => t.DueDate)
            .ThenByDescending(t => t.CreatedAtUtc)
            .ToArray();

        return Task.FromResult<IReadOnlyList<TaskItem>>(ordered);
    }

    public Task<TaskItem?> GetByIdAndUserIdAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Task.FromResult(_tasks.FirstOrDefault(t => t.Id == id && t.UserId == userId));

    public Task CreateAsync(TaskItem task, CancellationToken ct = default)
    {
        _tasks.Add(task);
        return Task.CompletedTask;
    }

    public Task<bool> UpdateAsync(TaskItem task, CancellationToken ct = default)
    {
        var index = _tasks.FindIndex(t => t.Id == task.Id && t.UserId == task.UserId);
        if (index < 0)
        {
            return Task.FromResult(false);
        }

        _tasks[index] = task;
        return Task.FromResult(true);
    }

    public Task<bool> DeleteAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        var removed = _tasks.RemoveAll(t => t.Id == id && t.UserId == userId);
        return Task.FromResult(removed > 0);
    }

    public Task<PublicStatsCounts> GetPublicStatsCountsAsync(CancellationToken ct = default)
    {
        var totalTasks = _tasks.Count;
        var completedTasks = _tasks.Count(t => t.Status == TaskItemStatus.Done);
        return Task.FromResult(new PublicStatsCounts(SimulatedUserCount, totalTasks, completedTasks));
    }
}

public sealed class FakeHealthProbe : IHealthProbe
{
    public bool IsHealthy { get; set; } = true;

    public Task<bool> CanConnectAsync(CancellationToken ct = default) =>
        Task.FromResult(IsHealthy);
}
