using BallastLane.Domain.Common;
using BallastLane.Domain.Entities;
using BallastLane.Infrastructure.Configuration;
using BallastLane.Infrastructure.Data;
using BallastLane.Infrastructure.Security;
using Npgsql;
using NpgsqlTypes;

namespace BallastLane.Tests.Infrastructure;

public sealed class PostgresRepositoriesIntegrationTests : IAsyncLifetime
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly PostgresUserRepository _userRepository;
    private readonly PostgresTaskRepository _taskRepository;
    private readonly DatabaseInitializer _initializer;
    private readonly List<Guid> _createdUserIds = [];

    public PostgresRepositoriesIntegrationTests()
    {
        DotEnvLoader.LoadFromAncestorDotEnv();
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings__DefaultConnection must be configured for PostgreSQL integration tests.");

        _connectionFactory = new NpgsqlConnectionFactory(connectionString);
        _userRepository = new PostgresUserRepository(_connectionFactory);
        _taskRepository = new PostgresTaskRepository(_connectionFactory);
        _initializer = new DatabaseInitializer(_connectionFactory, new Pbkdf2PasswordHasher(), new SystemClock());
    }

    public async Task InitializeAsync()
    {
        await _initializer.InitializeAsync();
    }

    public async Task DisposeAsync()
    {
        if (_createdUserIds.Count == 0)
        {
            return;
        }

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var cmd = new NpgsqlCommand("DELETE FROM users WHERE id = ANY(@ids);", connection);
        cmd.Parameters.Add(new NpgsqlParameter("@ids", NpgsqlDbType.Array | NpgsqlDbType.Uuid)
        {
            Value = _createdUserIds.ToArray()
        });
        await cmd.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task DatabaseInitializer_IsIdempotentAndSeedsDemoUserWithSampleTasks()
    {
        await _initializer.InitializeAsync();

        var demoUser = await _userRepository.GetByEmailAsync(DatabaseInitializer.DemoEmail);
        Assert.NotNull(demoUser);
        Assert.Equal(DatabaseInitializer.DemoFullName, demoUser.FullName);

        var hasher = new Pbkdf2PasswordHasher();
        Assert.True(hasher.VerifyPassword(DatabaseInitializer.DemoPassword, demoUser.PasswordHash));

        var demoTasks = await _taskRepository.GetByUserIdAsync(demoUser.Id, null);
        Assert.True(demoTasks.Count >= 3);
    }

    [Fact]
    public async Task PostgresUserRepository_CreateLookupAndEnforceUniqueEmail()
    {
        var userId = Guid.NewGuid();
        _createdUserIds.Add(userId);
        var uniqueEmail = $"repo-user-{userId:N}@ballastlane.test";

        var user = new User
        {
            Id = userId,
            FullName = "Repo Integration User",
            Email = uniqueEmail,
            PasswordHash = "PBKDF2$hash",
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await _userRepository.CreateAsync(user);
        Assert.True(createResult.IsSuccess);
        Assert.True(await _userRepository.ExistsByEmailAsync(uniqueEmail));

        var byEmail = await _userRepository.GetByEmailAsync(uniqueEmail);
        var byId = await _userRepository.GetByIdAsync(userId);
        Assert.NotNull(byEmail);
        Assert.NotNull(byId);
        Assert.Equal(userId, byEmail.Id);
        Assert.Equal("Repo Integration User", byId.FullName);

        var duplicateUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Duplicate",
            Email = uniqueEmail,
            PasswordHash = "PBKDF2$hash",
            CreatedAtUtc = DateTime.UtcNow
        };
        var duplicateResult = await _userRepository.CreateAsync(duplicateUser);
        Assert.True(duplicateResult.IsFailure);
        Assert.Equal(ErrorCodes.EmailAlreadyExists, duplicateResult.Error!.Code);
    }

    [Fact]
    public async Task PostgresTaskRepository_CrudFilteringOrderingAndOwnershipEnforcement()
    {
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        _createdUserIds.Add(ownerId);
        _createdUserIds.Add(otherUserId);

        await _userRepository.CreateAsync(new User
        {
            Id = ownerId,
            FullName = "Task Owner",
            Email = $"owner-{ownerId:N}@ballastlane.test",
            PasswordHash = "hash",
            CreatedAtUtc = DateTime.UtcNow
        });
        await _userRepository.CreateAsync(new User
        {
            Id = otherUserId,
            FullName = "Other User",
            Email = $"other-{otherUserId:N}@ballastlane.test",
            PasswordHash = "hash",
            CreatedAtUtc = DateTime.UtcNow
        });

        var now = DateTime.UtcNow;
        var task1 = new TaskItem
        {
            Id = Guid.NewGuid(),
            UserId = ownerId,
            Title = "Later Due",
            Description = "Desc 1",
            Status = TaskItemStatus.Todo,
            DueDate = new DateOnly(2026, 12, 10),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        var task2 = new TaskItem
        {
            Id = Guid.NewGuid(),
            UserId = ownerId,
            Title = "Earlier Due Done",
            Description = "Desc 2",
            Status = TaskItemStatus.Done,
            DueDate = new DateOnly(2026, 12, 2),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        await _taskRepository.CreateAsync(task1);
        await _taskRepository.CreateAsync(task2);

        var allOwnerTasks = await _taskRepository.GetByUserIdAsync(ownerId, null);
        Assert.Equal(2, allOwnerTasks.Count);
        Assert.Equal(task2.Id, allOwnerTasks[0].Id);
        Assert.Equal(task1.Id, allOwnerTasks[1].Id);

        var doneOnly = await _taskRepository.GetByUserIdAsync(ownerId, TaskItemStatus.Done);
        Assert.Single(doneOnly);
        Assert.Equal(task2.Id, doneOnly[0].Id);

        Assert.Null(await _taskRepository.GetByIdAndUserIdAsync(task1.Id, otherUserId));
        Assert.False(await _taskRepository.DeleteAsync(task1.Id, otherUserId));

        task1.Title = "Updated Title";
        task1.Status = TaskItemStatus.InProgress;
        task1.DueDate = new DateOnly(2026, 12, 12);
        task1.UpdatedAtUtc = now.AddMinutes(5);

        Assert.True(await _taskRepository.UpdateAsync(task1));
        var reloaded = await _taskRepository.GetByIdAndUserIdAsync(task1.Id, ownerId);
        Assert.NotNull(reloaded);
        Assert.Equal("Updated Title", reloaded.Title);
        Assert.Equal(TaskItemStatus.InProgress, reloaded.Status);
        Assert.Equal(new DateOnly(2026, 12, 12), reloaded.DueDate);

        var stats = await _taskRepository.GetPublicStatsCountsAsync();
        Assert.True(stats.TotalUsers >= 3);
        Assert.True(stats.TotalTasks >= 5);
        Assert.True(stats.CompletedTasks >= 2);

        Assert.True(await _taskRepository.DeleteAsync(task1.Id, ownerId));
        Assert.Null(await _taskRepository.GetByIdAndUserIdAsync(task1.Id, ownerId));
    }
}
