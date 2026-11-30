using BallastLane.Application.Abstractions;
using BallastLane.Application.DTOs;
using BallastLane.Domain.Common;

namespace BallastLane.Application.Services;

public sealed class HealthService : IHealthService
{
    private readonly IHealthProbe _healthProbe;
    private readonly IClock _clock;

    public HealthService(IHealthProbe healthProbe, IClock clock)
    {
        _healthProbe = healthProbe;
        _clock = clock;
    }

    public async Task<Result<HealthStatusDto>> CheckHealthAsync(CancellationToken ct = default)
    {
        var connected = await _healthProbe.CanConnectAsync(ct);
        if (!connected)
        {
            return Result<HealthStatusDto>.Failure(Error.Internal("Database connection check failed."));
        }

        return Result<HealthStatusDto>.Success(
            new HealthStatusDto(
                "ok",
                "connected",
                DtoMappings.FormatUtcTimestamp(_clock.UtcNow)));
    }
}
