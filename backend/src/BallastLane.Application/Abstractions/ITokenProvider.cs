using BallastLane.Domain.Entities;

namespace BallastLane.Application.Abstractions;

public sealed record TokenResult(string Token, DateTime ExpiresAtUtc);

public interface ITokenProvider
{
    TokenResult GenerateToken(User user);
}
