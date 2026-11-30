namespace BallastLane.Application.DTOs;

public sealed record TaskItemDto(
    Guid Id,
    Guid UserId,
    string Title,
    string Description,
    string Status,
    string DueDate,
    string CreatedAtUtc,
    string UpdatedAtUtc);

public sealed record SaveTaskRequestDto(
    string? Title,
    string? Description,
    string? Status,
    string? DueDate);

public sealed record PublicStatsCounts(
    int TotalUsers,
    int TotalTasks,
    int CompletedTasks);

public sealed record PublicStatsDto(
    int TotalUsers,
    int TotalTasks,
    int CompletedTasks,
    string ServerTimeUtc);

public sealed record HealthStatusDto(
    string Status,
    string Database,
    string TimestampUtc);
