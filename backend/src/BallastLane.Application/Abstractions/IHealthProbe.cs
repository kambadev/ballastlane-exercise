namespace BallastLane.Application.Abstractions;

public interface IHealthProbe
{
    Task<bool> CanConnectAsync(CancellationToken ct = default);
}
