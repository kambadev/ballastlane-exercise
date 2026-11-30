using BallastLane.Application.Abstractions;
using BallastLane.Application.DTOs;
using BallastLane.Domain.Entities;
using Npgsql;
using NpgsqlTypes;

namespace BallastLane.Infrastructure.Data;

public sealed class PostgresTaskRepository : ITaskRepository
{
    private const string SelectColumns =
        "id, user_id, title, description, status, due_date, created_at_utc, updated_at_utc";

    private readonly IDbConnectionFactory _connectionFactory;

    public PostgresTaskRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<TaskItem>> GetByUserIdAsync(
        Guid userId,
        TaskItemStatus? statusFilter,
        CancellationToken ct = default)
    {
        var sql = statusFilter.HasValue
            ? $"SELECT {SelectColumns} FROM tasks WHERE user_id = @user_id AND status = @status ORDER BY due_date ASC, created_at_utc DESC;"
            : $"SELECT {SelectColumns} FROM tasks WHERE user_id = @user_id ORDER BY due_date ASC, created_at_utc DESC;";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.Add(new NpgsqlParameter("@user_id", NpgsqlDbType.Uuid) { Value = userId });
        if (statusFilter.HasValue)
        {
            command.Parameters.Add(new NpgsqlParameter("@status", NpgsqlDbType.Varchar)
            {
                Value = statusFilter.Value.ToString()
            });
        }

        var items = new List<TaskItem>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            items.Add(DataReaderMappers.MapToTaskItem(reader));
        }

        return items;
    }

    public async Task<TaskItem?> GetByIdAndUserIdAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        var sql = $"SELECT {SelectColumns} FROM tasks WHERE id = @id AND user_id = @user_id LIMIT 1;";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.Add(new NpgsqlParameter("@id", NpgsqlDbType.Uuid) { Value = id });
        command.Parameters.Add(new NpgsqlParameter("@user_id", NpgsqlDbType.Uuid) { Value = userId });

        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? DataReaderMappers.MapToTaskItem(reader)
            : null;
    }

    public async Task CreateAsync(TaskItem task, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO tasks (id, user_id, title, description, status, due_date, created_at_utc, updated_at_utc)
            VALUES (@id, @user_id, @title, @description, @status, @due_date, @created_at_utc, @updated_at_utc);
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = BuildUpsertTaskCommand(connection, task, sql);
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task<bool> UpdateAsync(TaskItem task, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE tasks
            SET title = @title,
                description = @description,
                status = @status,
                due_date = @due_date,
                updated_at_utc = @updated_at_utc
            WHERE id = @id AND user_id = @user_id;
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = BuildUpsertTaskCommand(connection, task, sql);
        var affected = await command.ExecuteNonQueryAsync(ct);
        return affected > 0;
    }

    public async Task<bool> DeleteAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM tasks WHERE id = @id AND user_id = @user_id;";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.Add(new NpgsqlParameter("@id", NpgsqlDbType.Uuid) { Value = id });
        command.Parameters.Add(new NpgsqlParameter("@user_id", NpgsqlDbType.Uuid) { Value = userId });

        var affected = await command.ExecuteNonQueryAsync(ct);
        return affected > 0;
    }

    public async Task<PublicStatsCounts> GetPublicStatsCountsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                (SELECT COUNT(*) FROM users) AS total_users,
                (SELECT COUNT(*) FROM tasks) AS total_tasks,
                (SELECT COUNT(*) FROM tasks WHERE status = @done_status) AS completed_tasks;
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.Add(new NpgsqlParameter("@done_status", NpgsqlDbType.Varchar)
        {
            Value = TaskItemStatus.Done.ToString()
        });

        await using var reader = await command.ExecuteReaderAsync(ct);
        if (await reader.ReadAsync(ct))
        {
            return DataReaderMappers.MapToPublicStatsCounts(reader);
        }

        return new PublicStatsCounts(0, 0, 0);
    }

    public static NpgsqlCommand BuildUpsertTaskCommand(NpgsqlConnection connection, TaskItem task, string sql)
    {
        var command = new NpgsqlCommand(sql, connection);
        command.Parameters.Add(new NpgsqlParameter("@id", NpgsqlDbType.Uuid) { Value = task.Id });
        command.Parameters.Add(new NpgsqlParameter("@user_id", NpgsqlDbType.Uuid) { Value = task.UserId });
        command.Parameters.Add(new NpgsqlParameter("@title", NpgsqlDbType.Varchar) { Value = task.Title });
        command.Parameters.Add(new NpgsqlParameter("@description", NpgsqlDbType.Varchar) { Value = task.Description });
        command.Parameters.Add(new NpgsqlParameter("@status", NpgsqlDbType.Varchar) { Value = task.Status.ToString() });
        command.Parameters.Add(new NpgsqlParameter("@due_date", NpgsqlDbType.Date) { Value = task.DueDate });
        command.Parameters.Add(new NpgsqlParameter("@created_at_utc", NpgsqlDbType.TimestampTz)
        {
            Value = DateTime.SpecifyKind(task.CreatedAtUtc.ToUniversalTime(), DateTimeKind.Utc)
        });
        command.Parameters.Add(new NpgsqlParameter("@updated_at_utc", NpgsqlDbType.TimestampTz)
        {
            Value = DateTime.SpecifyKind(task.UpdatedAtUtc.ToUniversalTime(), DateTimeKind.Utc)
        });
        return command;
    }
}
