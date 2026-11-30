using System.Data;
using System.Security.Claims;
using BallastLane.Domain.Entities;
using BallastLane.Infrastructure.Data;
using BallastLane.Infrastructure.Security;
using BallastLane.Tests.Application;
using Microsoft.IdentityModel.JsonWebTokens;
using Npgsql;

namespace BallastLane.Tests.Infrastructure;

public sealed class DataReaderMappersAndSecurityTests
{
    [Fact]
    public void MapToUser_ValidDataReaderRow_MapsAllFieldsAndNormalizesUtc()
    {
        using var table = new DataTable();
        table.Columns.Add("id", typeof(Guid));
        table.Columns.Add("full_name", typeof(string));
        table.Columns.Add("email", typeof(string));
        table.Columns.Add("password_hash", typeof(string));
        table.Columns.Add("created_at_utc", typeof(DateTime));

        var userId = Guid.NewGuid();
        var created = new DateTime(2026, 11, 30, 19, 0, 0, DateTimeKind.Unspecified);
        table.Rows.Add(userId, "Alex Rivera", "demo@ballastlane.com", "PBKDF2$hash", created);

        using var reader = table.CreateDataReader();
        Assert.True(reader.Read());

        var mapped = DataReaderMappers.MapToUser(reader);

        Assert.Equal(userId, mapped.Id);
        Assert.Equal("Alex Rivera", mapped.FullName);
        Assert.Equal("demo@ballastlane.com", mapped.Email);
        Assert.Equal("PBKDF2$hash", mapped.PasswordHash);
        Assert.Equal(DateTimeKind.Utc, mapped.CreatedAtUtc.Kind);
        Assert.Equal(new DateTime(2026, 11, 30, 19, 0, 0, DateTimeKind.Utc), mapped.CreatedAtUtc);
    }

    [Fact]
    public void MapToTaskItem_ValidRowAndNullDescription_MapsStatusAndDueDateCorrectly()
    {
        using var table = new DataTable();
        table.Columns.Add("id", typeof(Guid));
        table.Columns.Add("user_id", typeof(Guid));
        table.Columns.Add("title", typeof(string));
        table.Columns.Add("description", typeof(string));
        table.Columns.Add("status", typeof(string));
        table.Columns.Add("due_date", typeof(DateTime));
        table.Columns.Add("created_at_utc", typeof(DateTime));
        table.Columns.Add("updated_at_utc", typeof(DateTime));

        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        table.Rows.Add(
            taskId,
            userId,
            "Architecture review",
            DBNull.Value,
            "InProgress",
            new DateTime(2026, 12, 5),
            new DateTime(2026, 11, 30, 18, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 30, 19, 0, 0, DateTimeKind.Utc));

        using var reader = table.CreateDataReader();
        Assert.True(reader.Read());

        var mapped = DataReaderMappers.MapToTaskItem(reader);

        Assert.Equal(taskId, mapped.Id);
        Assert.Equal(userId, mapped.UserId);
        Assert.Equal("Architecture review", mapped.Title);
        Assert.Equal(string.Empty, mapped.Description);
        Assert.Equal(TaskItemStatus.InProgress, mapped.Status);
        Assert.Equal(new DateOnly(2026, 12, 5), mapped.DueDate);
    }

    [Fact]
    public void MapToTaskItem_CorruptedDatabaseStatus_ThrowsInvalidOperationException()
    {
        using var table = new DataTable();
        table.Columns.Add("id", typeof(Guid));
        table.Columns.Add("user_id", typeof(Guid));
        table.Columns.Add("title", typeof(string));
        table.Columns.Add("description", typeof(string));
        table.Columns.Add("status", typeof(string));
        table.Columns.Add("due_date", typeof(DateTime));
        table.Columns.Add("created_at_utc", typeof(DateTime));
        table.Columns.Add("updated_at_utc", typeof(DateTime));

        table.Rows.Add(Guid.NewGuid(), Guid.NewGuid(), "Bad", "", "Archived", DateTime.UtcNow, DateTime.UtcNow, DateTime.UtcNow);

        using var reader = table.CreateDataReader();
        Assert.True(reader.Read());

        Assert.Throws<InvalidOperationException>(() => DataReaderMappers.MapToTaskItem(reader));
    }

    [Fact]
    public void MapToPublicStatsCounts_BigIntColumns_MapsCountsCleanly()
    {
        using var table = new DataTable();
        table.Columns.Add("total_users", typeof(long));
        table.Columns.Add("total_tasks", typeof(long));
        table.Columns.Add("completed_tasks", typeof(long));
        table.Rows.Add(3L, 12L, 5L);

        using var reader = table.CreateDataReader();
        Assert.True(reader.Read());

        var counts = DataReaderMappers.MapToPublicStatsCounts(reader);

        Assert.Equal(3, counts.TotalUsers);
        Assert.Equal(12, counts.TotalTasks);
        Assert.Equal(5, counts.CompletedTasks);
    }

    [Fact]
    public void CommandBuilders_PopulateTypedParameterizedQueriesWithoutStringInterpolation()
    {
        using var connection = new NpgsqlConnection();
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = "O'Reilly'; DROP TABLE users;--",
            Email = "oreilly@example.com",
            PasswordHash = "hash",
            CreatedAtUtc = DateTime.UtcNow
        };

        using var userCmd = PostgresUserRepository.BuildInsertUserCommand(connection, user, "INSERT INTO users VALUES (@id, @full_name, @email, @password_hash, @created_at_utc)");
        Assert.Equal(5, userCmd.Parameters.Count);
        Assert.DoesNotContain("DROP TABLE", userCmd.CommandText);
        Assert.Equal(user.FullName, userCmd.Parameters["@full_name"].Value);

        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Title = "Test'; DELETE FROM tasks;--",
            Description = "Safe parameterized payload",
            Status = TaskItemStatus.Done,
            DueDate = new DateOnly(2026, 12, 10),
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        using var taskCmd = PostgresTaskRepository.BuildUpsertTaskCommand(connection, task, "INSERT INTO tasks VALUES (@id, @user_id, @title, @description, @status, @due_date, @created_at_utc, @updated_at_utc)");
        Assert.Equal(8, taskCmd.Parameters.Count);
        Assert.DoesNotContain("DELETE FROM", taskCmd.CommandText);
        Assert.Equal("Done", taskCmd.Parameters["@status"].Value);
        Assert.Equal(new DateOnly(2026, 12, 10), taskCmd.Parameters["@due_date"].Value);
    }

    [Fact]
    public void Pbkdf2PasswordHasher_GeneratesSaltedHashesAndVerifiesConstantTime()
    {
        var hasher = new Pbkdf2PasswordHasher();

        var hash1 = hasher.HashPassword("DemoPass123!");
        var hash2 = hasher.HashPassword("DemoPass123!");

        Assert.NotEqual(hash1, hash2);
        Assert.True(hasher.VerifyPassword("DemoPass123!", hash1));
        Assert.True(hasher.VerifyPassword("DemoPass123!", hash2));
        Assert.False(hasher.VerifyPassword("WrongPass123!", hash1));
        Assert.False(hasher.VerifyPassword("DemoPass123!", "malformed-hash"));
    }

    [Fact]
    public void JwtTokenProvider_GeneratesValidJwtWithUserClaimsAndExpiry()
    {
        var clock = new FakeClock(new DateTime(2026, 11, 30, 19, 0, 0, DateTimeKind.Utc));
        var options = new JwtOptions
        {
            Secret = "UnitTesting-SuperSecretSigningKey-Min32BytesLong!",
            Issuer = "BallastLane.Api",
            Audience = "BallastLane.Client",
            ExpirationHours = 24
        };
        var provider = new JwtTokenProvider(options, clock);
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Alex Rivera",
            Email = "demo@ballastlane.com",
            PasswordHash = "hash",
            CreatedAtUtc = clock.UtcNow
        };

        var tokenResult = provider.GenerateToken(user);

        var parsed = new JsonWebTokenHandler().ReadJsonWebToken(tokenResult.Token);
        Assert.Equal(user.Id.ToString(), parsed.Subject);
        Assert.Equal("demo@ballastlane.com", parsed.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal(clock.UtcNow.AddHours(24), tokenResult.ExpiresAtUtc);
    }
}
