using BallastLane.Domain.Common;
using BallastLane.Domain.Entities;

namespace BallastLane.Application.Abstractions;

public interface IUserRepository
{
    Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default);
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Result> CreateAsync(User user, CancellationToken ct = default);
}
