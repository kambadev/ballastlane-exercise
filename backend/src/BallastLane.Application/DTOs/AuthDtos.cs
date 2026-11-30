namespace BallastLane.Application.DTOs;

public sealed record UserDto(
    Guid Id,
    string FullName,
    string Email,
    string CreatedAtUtc);

public sealed record AuthResponseDto(
    string Token,
    string ExpiresAtUtc,
    UserDto User);

public sealed record RegisterRequestDto(
    string? FullName,
    string? Email,
    string? Password);

public sealed record LoginRequestDto(
    string? Email,
    string? Password);
