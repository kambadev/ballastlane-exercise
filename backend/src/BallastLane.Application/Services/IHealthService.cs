using BallastLane.Application.DTOs;
using BallastLane.Domain.Common;

namespace BallastLane.Application.Services;

public interface IHealthService
{
    Task<Result<HealthStatusDto>> CheckHealthAsync(CancellationToken ct = default);
}
