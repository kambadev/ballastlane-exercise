using System.Text.RegularExpressions;
using BallastLane.Application.DTOs;
using BallastLane.Domain.Common;

namespace BallastLane.Application.Validation;

public sealed record ValidatedRegisterInput(
    string FullName,
    string NormalizedEmail,
    string Password);

public sealed record ValidatedLoginInput(
    string NormalizedEmail,
    string Password);

public static partial class AuthValidator
{
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();

    public static Result<ValidatedRegisterInput> ValidateRegister(RegisterRequestDto? request)
    {
        if (request is null)
        {
            return Result<ValidatedRegisterInput>.Failure(
                Error.Validation(new Dictionary<string, string[]>
                {
                    ["body"] = ["Request body is required."]
                }));
        }

        var errors = new Dictionary<string, string[]>();

        var trimmedName = request.FullName?.Trim() ?? string.Empty;
        if (trimmedName.Length is < 2 or > 100)
        {
            errors["fullName"] = ["Full name is required and must be between 2 and 100 characters."];
        }

        var normalizedEmail = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrEmpty(normalizedEmail) ||
            normalizedEmail.Length > 255 ||
            !EmailPattern().IsMatch(normalizedEmail))
        {
            errors["email"] = ["A valid email address up to 255 characters is required."];
        }

        var password = request.Password ?? string.Empty;
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 8 or > 128)
        {
            errors["password"] = ["Password is required and must be between 8 and 128 characters."];
        }

        if (errors.Count > 0)
        {
            return Result<ValidatedRegisterInput>.Failure(Error.Validation(errors));
        }

        return Result<ValidatedRegisterInput>.Success(
            new ValidatedRegisterInput(trimmedName, normalizedEmail, password));
    }

    public static Result<ValidatedLoginInput> ValidateLogin(LoginRequestDto? request)
    {
        if (request is null)
        {
            return Result<ValidatedLoginInput>.Failure(
                Error.Validation(new Dictionary<string, string[]>
                {
                    ["body"] = ["Request body is required."]
                }));
        }

        var errors = new Dictionary<string, string[]>();

        var normalizedEmail = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrEmpty(normalizedEmail))
        {
            errors["email"] = ["Email is required."];
        }

        var password = request.Password ?? string.Empty;
        if (string.IsNullOrWhiteSpace(password))
        {
            errors["password"] = ["Password is required."];
        }

        if (errors.Count > 0)
        {
            return Result<ValidatedLoginInput>.Failure(Error.Validation(errors));
        }

        return Result<ValidatedLoginInput>.Success(
            new ValidatedLoginInput(normalizedEmail, password));
    }
}
