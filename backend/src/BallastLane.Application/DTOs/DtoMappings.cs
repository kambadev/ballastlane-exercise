using System.Globalization;
using BallastLane.Domain.Entities;

namespace BallastLane.Application.DTOs;

public static class DtoMappings
{
    public static string FormatUtcTimestamp(DateTime utcDateTime) =>
        utcDateTime.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

    public static string FormatIsoDate(DateOnly date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static UserDto ToDto(this User user) =>
        new(
            user.Id,
            user.FullName,
            user.Email,
            FormatUtcTimestamp(user.CreatedAtUtc));

    public static TaskItemDto ToDto(this TaskItem task) =>
        new(
            task.Id,
            task.UserId,
            task.Title,
            task.Description,
            task.Status.ToString(),
            FormatIsoDate(task.DueDate),
            FormatUtcTimestamp(task.CreatedAtUtc),
            FormatUtcTimestamp(task.UpdatedAtUtc));
}
