using BallastLane.Application.Abstractions;

namespace BallastLane.Infrastructure.Security;

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
