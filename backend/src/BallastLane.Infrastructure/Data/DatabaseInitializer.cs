using BallastLane.Application.Abstractions;
using BallastLane.Domain.Entities;
using Npgsql;
using NpgsqlTypes;

namespace BallastLane.Infrastructure.Data;

public sealed class DatabaseInitializer
{
    public const string DemoEmail = "demo@ballastlane.com";
    public const string DemoPassword = "DemoPass123!";
    public const string DemoFullName = "Alex Rivera (Demo)";
    public static readonly Guid DemoUserId = Guid.Parse("b6d9a2e0-1c4f-4d8a-9b2c-111111111111");

    private const string SchemaSql = """
        CREATE TABLE IF NOT EXISTS users (
            id UUID PRIMARY KEY,
            full_name VARCHAR(100) NOT NULL,
            email VARCHAR(255) NOT NULL UNIQUE,
            password_hash VARCHAR(512) NOT NULL,
            created_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
        );

        CREATE TABLE IF NOT EXISTS tasks (
            id UUID PRIMARY KEY,
            user_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
            title VARCHAR(150) NOT NULL,
            description VARCHAR(1000) NOT NULL DEFAULT '',
            status VARCHAR(20) NOT NULL CHECK (status IN ('Todo', 'InProgress', 'Done')),
            due_date DATE NOT NULL,
            created_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
            updated_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
        );

        CREATE INDEX IF NOT EXISTS idx_tasks_user_status_due
            ON tasks (user_id, status, due_date);
        """;

    private readonly IDbConnectionFactory _connectionFactory;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IClock _clock;

    public DatabaseInitializer(
        IDbConnectionFactory connectionFactory,
        IPasswordHasher passwordHasher,
        IClock clock)
    {
        _connectionFactory = connectionFactory;
        _passwordHasher = passwordHasher;
        _clock = clock;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using (var schemaCommand = new NpgsqlCommand(SchemaSql, connection))
        {
            await schemaCommand.ExecuteNonQueryAsync(ct);
        }

        await SeedDemoDataIfMissingAsync(connection, ct);
    }

    private async Task SeedDemoDataIfMissingAsync(NpgsqlConnection connection, CancellationToken ct)
    {
        await using var transaction = await connection.BeginTransactionAsync(ct);

        const string checkSql = "SELECT EXISTS (SELECT 1 FROM users WHERE email = @email);";
        await using (var checkCmd = new NpgsqlCommand(checkSql, connection, transaction))
        {
            checkCmd.Parameters.Add(new NpgsqlParameter("@email", NpgsqlDbType.Varchar) { Value = DemoEmail });
            var exists = await checkCmd.ExecuteScalarAsync(ct);
            if (exists is true)
            {
                await transaction.CommitAsync(ct);
                return;
            }
        }

        var now = DateTime.SpecifyKind(_clock.UtcNow.ToUniversalTime(), DateTimeKind.Utc);
        var today = DateOnly.FromDateTime(now);

        var demoUser = new User
        {
            Id = DemoUserId,
            FullName = DemoFullName,
            Email = DemoEmail,
            PasswordHash = _passwordHasher.HashPassword(DemoPassword),
            CreatedAtUtc = now
        };

        const string insertUserSql = """
            INSERT INTO users (id, full_name, email, password_hash, created_at_utc)
            VALUES (@id, @full_name, @email, @password_hash, @created_at_utc)
            ON CONFLICT (email) DO NOTHING;
            """;

        await using (var insertUserCmd = PostgresUserRepository.BuildInsertUserCommand(connection, demoUser, insertUserSql))
        {
            insertUserCmd.Transaction = transaction;
            var insertedRows = await insertUserCmd.ExecuteNonQueryAsync(ct);
            if (insertedRows == 0)
            {
                await transaction.CommitAsync(ct);
                return;
            }
        }

        var sampleTasks = new[]
        {
            new TaskItem
            {
                Id = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae1"),
                UserId = DemoUserId,
                Title = "Lock shared REST API contract",
                Description = "Finalize camelCase DTOs, JWT bearer rules, and structured error envelopes.",
                Status = TaskItemStatus.Done,
                DueDate = today.AddDays(-1),
                CreatedAtUtc = now.AddMinutes(-30),
                UpdatedAtUtc = now.AddMinutes(-10)
            },
            new TaskItem
            {
                Id = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae2"),
                UserId = DemoUserId,
                Title = "Prepare architecture walkthrough",
                Description = "Highlight Clean Architecture boundaries and pure ADO.NET repositories.",
                Status = TaskItemStatus.InProgress,
                DueDate = today.AddDays(2),
                CreatedAtUtc = now.AddMinutes(-20),
                UpdatedAtUtc = now.AddMinutes(-5)
            },
            new TaskItem
            {
                Id = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae3"),
                UserId = DemoUserId,
                Title = "Verify 3-layer xUnit TDD suite",
                Description = "Confirm Application, Data Access, and API endpoint tests pass 100%.",
                Status = TaskItemStatus.Todo,
                DueDate = today.AddDays(5),
                CreatedAtUtc = now.AddMinutes(-15),
                UpdatedAtUtc = now.AddMinutes(-15)
            },
            new TaskItem
            {
                Id = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae4"),
                UserId = DemoUserId,
                Title = "Run Playwright E2E verification",
                Description = "Validate demo login, task status filtering, CRUD modals, and zero console errors.",
                Status = TaskItemStatus.Todo,
                DueDate = today.AddDays(8),
                CreatedAtUtc = now.AddMinutes(-5),
                UpdatedAtUtc = now.AddMinutes(-5)
            }
        };

        const string insertTaskSql = """
            INSERT INTO tasks (id, user_id, title, description, status, due_date, created_at_utc, updated_at_utc)
            VALUES (@id, @user_id, @title, @description, @status, @due_date, @created_at_utc, @updated_at_utc);
            """;

        foreach (var sampleTask in sampleTasks)
        {
            await using var insertTaskCmd = PostgresTaskRepository.BuildUpsertTaskCommand(connection, sampleTask, insertTaskSql);
            insertTaskCmd.Transaction = transaction;
            await insertTaskCmd.ExecuteNonQueryAsync(ct);
        }

        await transaction.CommitAsync(ct);
    }
}
