using BallastLane.Application.DTOs;
using BallastLane.Application.Services;
using BallastLane.Domain.Common;

namespace BallastLane.Tests.Application;

public sealed class TaskServiceTests
{
    private readonly InMemoryTaskRepository _taskRepository = new();
    private readonly FakeClock _clock = new();
    private readonly TaskService _sut;
    private readonly Guid _userA = Guid.NewGuid();
    private readonly Guid _userB = Guid.NewGuid();

    public TaskServiceTests()
    {
        _sut = new TaskService(_taskRepository, _clock);
    }

    [Fact]
    public async Task CreateTaskAsync_ValidPayloadWithNullDescription_TrimsTitleAndDefaultsDescription()
    {
        var request = new SaveTaskRequestDto(
            "  Write unit tests for TaskService  ",
            null,
            "Todo",
            "2026-12-07");

        var result = await _sut.CreateTaskAsync(_userA, request);

        Assert.True(result.IsSuccess);
        Assert.Equal(_userA, result.Value.UserId);
        Assert.Equal("Write unit tests for TaskService", result.Value.Title);
        Assert.Equal(string.Empty, result.Value.Description);
        Assert.Equal("Todo", result.Value.Status);
        Assert.Equal("2026-12-07", result.Value.DueDate);
        Assert.Equal("2026-11-30T19:00:00Z", result.Value.CreatedAtUtc);
    }

    [Theory]
    [InlineData("", "Desc", "Todo", "2026-12-07", "title")]
    [InlineData("   ", "Desc", "Todo", "2026-12-07", "title")]
    [InlineData("Valid", "Desc", "todo", "2026-12-07", "status")]
    [InlineData("Valid", "Desc", "0", "2026-12-07", "status")]
    [InlineData("Valid", "Desc", "Blocked", "2026-12-07", "status")]
    [InlineData("Valid", "Desc", "Todo", "12/07/2026", "dueDate")]
    [InlineData("Valid", "Desc", "Todo", "2026-02-30", "dueDate")]
    [InlineData("Valid", "Desc", "Todo", "", "dueDate")]
    public async Task CreateTaskAsync_InvalidFields_ReturnsValidationError(
        string title,
        string description,
        string status,
        string dueDate,
        string expectedField)
    {
        var result = await _sut.CreateTaskAsync(_userA, new SaveTaskRequestDto(title, description, status, dueDate));

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.ValidationError, result.Error!.Code);
        Assert.Contains(expectedField, result.Error.FieldErrors!.Keys);
    }

    [Fact]
    public async Task CreateTaskAsync_ExceedingTitleAndDescriptionLengths_ReturnsValidationError()
    {
        var request = new SaveTaskRequestDto(
            new string('T', 151),
            new string('D', 1001),
            "InProgress",
            "2026-12-07");

        var result = await _sut.CreateTaskAsync(_userA, request);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.ValidationError, result.Error!.Code);
        Assert.Contains("title", result.Error.FieldErrors!.Keys);
        Assert.Contains("description", result.Error.FieldErrors.Keys);
    }

    [Fact]
    public async Task GetUserTasksAsync_FiltersByOwnerStatusAndOrdersByDueDateAscCreatedDesc()
    {
        _clock.UtcNow = new DateTime(2026, 11, 30, 18, 0, 0, DateTimeKind.Utc);
        await _sut.CreateTaskAsync(_userA, new SaveTaskRequestDto("Older same due", "", "Todo", "2026-12-05"));

        _clock.UtcNow = new DateTime(2026, 11, 30, 19, 0, 0, DateTimeKind.Utc);
        await _sut.CreateTaskAsync(_userA, new SaveTaskRequestDto("Newer same due", "", "Todo", "2026-12-05"));
        await _sut.CreateTaskAsync(_userA, new SaveTaskRequestDto("Earlier due", "", "Done", "2026-12-01"));
        await _sut.CreateTaskAsync(_userB, new SaveTaskRequestDto("Other user task", "", "Todo", "2026-12-01"));

        var allUserA = await _sut.GetUserTasksAsync(_userA, null);
        var todoOnly = await _sut.GetUserTasksAsync(_userA, "Todo");
        var badFilter = await _sut.GetUserTasksAsync(_userA, "InvalidStatus");

        Assert.True(allUserA.IsSuccess);
        Assert.Equal(3, allUserA.Value.Count);
        Assert.Equal("Earlier due", allUserA.Value[0].Title);
        Assert.Equal("Newer same due", allUserA.Value[1].Title);
        Assert.Equal("Older same due", allUserA.Value[2].Title);

        Assert.True(todoOnly.IsSuccess);
        Assert.Equal(2, todoOnly.Value.Count);

        Assert.True(badFilter.IsFailure);
        Assert.Equal(ErrorCodes.ValidationError, badFilter.Error!.Code);
        Assert.Contains("status", badFilter.Error.FieldErrors!.Keys);
    }

    [Fact]
    public async Task CrossUserAccess_GetUpdateDeleteTaskOwnedByAnotherUser_ReturnsNotFound()
    {
        var created = await _sut.CreateTaskAsync(_userA, new SaveTaskRequestDto("Private Task", "Secret", "Todo", "2026-12-10"));
        var taskId = created.Value.Id;

        var getOther = await _sut.GetUserTaskByIdAsync(_userB, taskId);
        var updateOther = await _sut.UpdateTaskAsync(_userB, taskId, new SaveTaskRequestDto("Hijack", "", "Done", "2026-12-10"));
        var deleteOther = await _sut.DeleteTaskAsync(_userB, taskId);

        Assert.True(getOther.IsFailure);
        Assert.Equal(ErrorCodes.NotFound, getOther.Error!.Code);
        Assert.True(updateOther.IsFailure);
        Assert.Equal(ErrorCodes.NotFound, updateOther.Error!.Code);
        Assert.True(deleteOther.IsFailure);
        Assert.Equal(ErrorCodes.NotFound, deleteOther.Error!.Code);

        var ownerStillSees = await _sut.GetUserTaskByIdAsync(_userA, taskId);
        Assert.True(ownerStillSees.IsSuccess);
        Assert.Equal("Private Task", ownerStillSees.Value.Title);
    }

    [Fact]
    public async Task UpdateAndDeleteTask_OwnerCanUpdateAndDeleteSuccessfully()
    {
        var created = await _sut.CreateTaskAsync(_userA, new SaveTaskRequestDto("Draft", "Initial", "Todo", "2026-12-05"));
        _clock.UtcNow = new DateTime(2026, 11, 30, 20, 30, 0, DateTimeKind.Utc);

        var updated = await _sut.UpdateTaskAsync(
            _userA,
            created.Value.Id,
            new SaveTaskRequestDto("Final", "Completed", "Done", "2026-12-08"));

        Assert.True(updated.IsSuccess);
        Assert.Equal("Final", updated.Value.Title);
        Assert.Equal("Completed", updated.Value.Description);
        Assert.Equal("Done", updated.Value.Status);
        Assert.Equal("2026-12-08", updated.Value.DueDate);
        Assert.Equal("2026-11-30T20:30:00Z", updated.Value.UpdatedAtUtc);

        var deleted = await _sut.DeleteTaskAsync(_userA, created.Value.Id);
        var deletedAgain = await _sut.DeleteTaskAsync(_userA, created.Value.Id);

        Assert.True(deleted.IsSuccess);
        Assert.True(deletedAgain.IsFailure);
        Assert.Equal(ErrorCodes.NotFound, deletedAgain.Error!.Code);
    }

    [Fact]
    public async Task GetPublicStatsAndHealthCheck_ReturnExpectedDtos()
    {
        _taskRepository.SimulatedUserCount = 2;
        await _sut.CreateTaskAsync(_userA, new SaveTaskRequestDto("T1", "", "Todo", "2026-12-05"));
        await _sut.CreateTaskAsync(_userA, new SaveTaskRequestDto("T2", "", "Done", "2026-12-06"));

        var stats = await _sut.GetPublicStatsAsync();

        Assert.Equal(2, stats.TotalUsers);
        Assert.Equal(2, stats.TotalTasks);
        Assert.Equal(1, stats.CompletedTasks);
        Assert.Equal("2026-11-30T19:00:00Z", stats.ServerTimeUtc);

        var probe = new FakeHealthProbe { IsHealthy = true };
        var healthService = new HealthService(probe, _clock);
        var okHealth = await healthService.CheckHealthAsync();
        Assert.True(okHealth.IsSuccess);
        Assert.Equal("ok", okHealth.Value.Status);
        Assert.Equal("connected", okHealth.Value.Database);

        probe.IsHealthy = false;
        var failedHealth = await healthService.CheckHealthAsync();
        Assert.True(failedHealth.IsFailure);
        Assert.Equal(ErrorCodes.InternalError, failedHealth.Error!.Code);
    }
}
