using BallastLane.Api.Contracts;
using BallastLane.Application.DTOs;
using BallastLane.Application.Services;
using BallastLane.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BallastLane.Api.Controllers;

[ApiController]
[Produces("application/json")]
public sealed class SystemAuthUsersController : ControllerBase
{
    private readonly IHealthService _healthService;
    private readonly IAuthService _authService;

    public SystemAuthUsersController(IHealthService healthService, IAuthService authService)
    {
        _healthService = healthService;
        _authService = authService;
    }

    [AllowAnonymous]
    [HttpGet("/api/health")]
    public async Task<IActionResult> GetHealth(CancellationToken ct)
    {
        var result = await _healthService.CheckHealthAsync(ct);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.Error!.ToActionResult();
    }

    [AllowAnonymous]
    [HttpPost("/api/auth/register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto? request, CancellationToken ct)
    {
        var result = await _authService.RegisterAsync(request, ct);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, result.Value)
            : result.Error!.ToActionResult();
    }

    [AllowAnonymous]
    [HttpPost("/api/auth/login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto? request, CancellationToken ct)
    {
        var result = await _authService.LoginAsync(request, ct);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.Error!.ToActionResult();
    }

    [Authorize]
    [HttpGet("/api/users/me")]
    public async Task<IActionResult> GetCurrentUser(CancellationToken ct)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Error.Unauthorized().ToActionResult();
        }

        var result = await _authService.GetCurrentUserAsync(userId, ct);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.Error!.ToActionResult();
    }
}
