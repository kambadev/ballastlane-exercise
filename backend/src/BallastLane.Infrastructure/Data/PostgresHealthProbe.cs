using BallastLane.Application.Abstractions;
using Npgsql;

namespace BallastLane.Infrastructure.Data;

public sealed class PostgresHealthProbe : IHealthProbe
{
    private readonly IDbConnectionFactory _connectionFactory;

    public PostgresHealthProbe(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<bool> CanConnectAsync(CancellationToken ct = default)
    {
        try
        {
            await using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync(ct);
            await using var command = new NpgsqlCommand("SELECT 1;", connection);
            var result = await command.ExecuteScalarAsync(ct);
            return result is not null;
        }
        catch
        {
            return false;
        }
    }
}
