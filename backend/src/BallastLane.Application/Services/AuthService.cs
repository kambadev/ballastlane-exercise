using BallastLane.Application.Abstractions;
using BallastLane.Application.DTOs;
using BallastLane.Application.Validation;
using BallastLane.Domain.Common;
using BallastLane.Domain.Entities;

namespace BallastLane.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenProvider _tokenProvider;
    private readonly IClock _clock;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ITokenProvider tokenProvider,
        IClock clock)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenProvider = tokenProvider;
        _clock = clock;
    }

    public async Task<Result<AuthResponseDto>> RegisterAsync(RegisterRequestDto? request, CancellationToken ct = default)
    {
        var validation = AuthValidator.ValidateRegister(request);
        if (validation.IsFailure)
        {
            return Result<AuthResponseDto>.Failure(validation.Error!);
        }

        var input = validation.Value;
        if (await _userRepository.ExistsByEmailAsync(input.NormalizedEmail, ct))
        {
            return Result<AuthResponseDto>.Failure(Error.EmailAlreadyExists());
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = input.FullName,
            Email = input.NormalizedEmail,
            PasswordHash = _passwordHasher.HashPassword(input.Password),
            CreatedAtUtc = _clock.UtcNow
        };

        var createResult = await _userRepository.CreateAsync(user, ct);
        if (createResult.IsFailure)
        {
            return Result<AuthResponseDto>.Failure(createResult.Error!);
        }

        return Result<AuthResponseDto>.Success(BuildAuthResponse(user));
    }

    public async Task<Result<AuthResponseDto>> LoginAsync(LoginRequestDto? request, CancellationToken ct = default)
    {
        var validation = AuthValidator.ValidateLogin(request);
        if (validation.IsFailure)
        {
            return Result<AuthResponseDto>.Failure(validation.Error!);
        }

        var input = validation.Value;
        var user = await _userRepository.GetByEmailAsync(input.NormalizedEmail, ct);
        if (user is null || !_passwordHasher.VerifyPassword(input.Password, user.PasswordHash))
        {
            return Result<AuthResponseDto>.Failure(Error.InvalidCredentials());
        }

        return Result<AuthResponseDto>.Success(BuildAuthResponse(user));
    }

    public async Task<Result<UserDto>> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        if (userId == Guid.Empty)
        {
            return Result<UserDto>.Failure(Error.Unauthorized());
        }

        var user = await _userRepository.GetByIdAsync(userId, ct);
        if (user is null)
        {
            return Result<UserDto>.Failure(Error.Unauthorized());
        }

        return Result<UserDto>.Success(user.ToDto());
    }

    private AuthResponseDto BuildAuthResponse(User user)
    {
        var tokenResult = _tokenProvider.GenerateToken(user);
        return new AuthResponseDto(
            tokenResult.Token,
            DtoMappings.FormatUtcTimestamp(tokenResult.ExpiresAtUtc),
            user.ToDto());
    }
}
