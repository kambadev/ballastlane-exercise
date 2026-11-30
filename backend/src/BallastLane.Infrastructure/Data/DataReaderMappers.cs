using System.Data.Common;
using System.Globalization;
using BallastLane.Application.DTOs;
using BallastLane.Application.Validation;
using BallastLane.Domain.Entities;

namespace BallastLane.Infrastructure.Data;

public static class DataReaderMappers
{
    public static User MapToUser(DbDataReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        return new User
        {
            Id = ReadGuid(reader, "id"),
            FullName = reader.GetString(reader.GetOrdinal("full_name")),
            Email = reader.GetString(reader.GetOrdinal("email")),
            PasswordHash = reader.GetString(reader.GetOrdinal("password_hash")),
            CreatedAtUtc = ReadUtcDateTime(reader, "created_at_utc")
        };
    }

    public static TaskItem MapToTaskItem(DbDataReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var rawStatus = reader.GetString(reader.GetOrdinal("status"));
        if (!TaskValidator.TryParseExactStatus(rawStatus, out var parsedStatus))
        {
            throw new InvalidOperationException($"Invalid task status '{rawStatus}' stored in database.");
        }

        var descriptionOrdinal = reader.GetOrdinal("description");
        var description = reader.IsDBNull(descriptionOrdinal)
            ? string.Empty
            : reader.GetString(descriptionOrdinal);

        return new TaskItem
        {
            Id = ReadGuid(reader, "id"),
            UserId = ReadGuid(reader, "user_id"),
            Title = reader.GetString(reader.GetOrdinal("title")),
            Description = description,
            Status = parsedStatus,
            DueDate = ReadDateOnly(reader, "due_date"),
            CreatedAtUtc = ReadUtcDateTime(reader, "created_at_utc"),
            UpdatedAtUtc = ReadUtcDateTime(reader, "updated_at_utc")
        };
    }

    public static PublicStatsCounts MapToPublicStatsCounts(DbDataReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var totalUsers = Convert.ToInt32(reader.GetValue(reader.GetOrdinal("total_users")), CultureInfo.InvariantCulture);
        var totalTasks = Convert.ToInt32(reader.GetValue(reader.GetOrdinal("total_tasks")), CultureInfo.InvariantCulture);
        var completedTasks = Convert.ToInt32(reader.GetValue(reader.GetOrdinal("completed_tasks")), CultureInfo.InvariantCulture);

        return new PublicStatsCounts(totalUsers, totalTasks, completedTasks);
    }

    private static Guid ReadGuid(DbDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);
        var raw = reader.GetValue(ordinal);
        return raw switch
        {
            Guid guid => guid,
            string text => Guid.Parse(text),
            _ => reader.GetGuid(ordinal)
        };
    }

    private static DateOnly ReadDateOnly(DbDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);
        var raw = reader.GetValue(ordinal);
        return raw switch
        {
            DateOnly dateOnly => dateOnly,
            DateTime dateTime => DateOnly.FromDateTime(dateTime),
            string text => DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture),
            _ => reader.GetFieldValue<DateOnly>(ordinal)
        };
    }

    private static DateTime ReadUtcDateTime(DbDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);
        var dt = reader.GetDateTime(ordinal);
        return dt.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(dt, DateTimeKind.Utc)
            : dt.ToUniversalTime();
    }
}
