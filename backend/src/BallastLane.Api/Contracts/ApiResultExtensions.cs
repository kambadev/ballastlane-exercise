using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BallastLane.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace BallastLane.Api.Contracts;

public static class ApiResultExtensions
{
    public static IActionResult ToActionResult(this Error error)
    {
        return error.Code switch
        {
            ErrorCodes.ValidationError => new BadRequestObjectResult(
                new ApiErrorResponse(
                    error.Code,
                    error.Message,
                    error.FieldErrors ?? new Dictionary<string, string[]>())),

            ErrorCodes.InvalidCredentials or ErrorCodes.Unauthorized => new UnauthorizedObjectResult(
                new ApiErrorResponse(error.Code, error.Message)),

            ErrorCodes.NotFound => new NotFoundObjectResult(
                new ApiErrorResponse(error.Code, error.Message)),

            ErrorCodes.EmailAlreadyExists => new ConflictObjectResult(
                new ApiErrorResponse(error.Code, error.Message)),

            _ => new ObjectResult(new ApiErrorResponse(error.Code, error.Message))
            {
                StatusCode = StatusCodes.Status500InternalServerError
            }
        };
    }

    public static bool TryGetUserId(this ClaimsPrincipal user, out Guid userId)
    {
        var raw = user.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? user.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(raw, out userId) && userId != Guid.Empty;
    }
}
