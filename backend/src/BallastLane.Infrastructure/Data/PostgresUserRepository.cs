using BallastLane.Application.Abstractions;
using BallastLane.Domain.Common;
using BallastLane.Domain.Entities;
using Npgsql;
using NpgsqlTypes;

namespace BallastLane.Infrastructure.Data;

public sealed class PostgresUserRepository : IUserRepository
{
    private const string SelectColumns = "id, full_name, email, password_hash, created_at_utc";
    private readonly IDbConnectionFactory _connectionFactory;

    public PostgresUserRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken ct = default)
    {
        const string sql = "SELECT EXISTS (SELECT 1 FROM users WHERE email = @email);";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.Add(new NpgsqlParameter("@email", NpgsqlDbType.Varchar) { Value = normalizedEmail });

        var scalar = await command.ExecuteScalarAsync(ct);
        return scalar is true;
    }

    public async Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default)
    {
        var sql = $"SELECT {SelectColumns} FROM users WHERE email = @email LIMIT 1;";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.Add(new NpgsqlParameter("@email", NpgsqlDbType.Varchar) { Value = normalizedEmail });

        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? DataReaderMappers.MapToUser(reader)
            : null;
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var sql = $"SELECT {SelectColumns} FROM users WHERE id = @id LIMIT 1;";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.Add(new NpgsqlParameter("@id", NpgsqlDbType.Uuid) { Value = id });

        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? DataReaderMappers.MapToUser(reader)
            : null;
    }

    public async Task<Result> CreateAsync(User user, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO users (id, full_name, email, password_hash, created_at_utc)
            VALUES (@id, @full_name, @email, @password_hash, @created_at_utc);
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = BuildInsertUserCommand(connection, user, sql);

        try
        {
            await command.ExecuteNonQueryAsync(ct);
            return Result.Success();
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Result.Failure(Error.EmailAlreadyExists());
        }
    }

    public static NpgsqlCommand BuildInsertUserCommand(NpgsqlConnection connection, User user, string sql)
    {
        var command = new NpgsqlCommand(sql, connection);
        command.Parameters.Add(new NpgsqlParameter("@id", NpgsqlDbType.Uuid) { Value = user.Id });
        command.Parameters.Add(new NpgsqlParameter("@full_name", NpgsqlDbType.Varchar) { Value = user.FullName });
        command.Parameters.Add(new NpgsqlParameter("@email", NpgsqlDbType.Varchar) { Value = user.Email });
        command.Parameters.Add(new NpgsqlParameter("@password_hash", NpgsqlDbType.Varchar) { Value = user.PasswordHash });
        command.Parameters.Add(new NpgsqlParameter("@created_at_utc", NpgsqlDbType.TimestampTz)
        {
            Value = DateTime.SpecifyKind(user.CreatedAtUtc.ToUniversalTime(), DateTimeKind.Utc)
        });
        return command;
    }
}
