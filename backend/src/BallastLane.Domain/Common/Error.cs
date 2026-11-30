namespace BallastLane.Domain.Common;

public static class ErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string EmailAlreadyExists = "EMAIL_ALREADY_EXISTS";
    public const string NotFound = "NOT_FOUND";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string InternalError = "INTERNAL_ERROR";
}

public sealed record Error(
    string Code,
    string Message,
    IReadOnlyDictionary<string, string[]>? FieldErrors = null)
{
    public static Error Validation(
        IReadOnlyDictionary<string, string[]> fieldErrors,
        string message = "One or more validation errors occurred.") =>
        new(ErrorCodes.ValidationError, message, fieldErrors);

    public static Error InvalidCredentials(string message = "Invalid email or password.") =>
        new(ErrorCodes.InvalidCredentials, message);

    public static Error EmailAlreadyExists(string message = "An account with this email already exists.") =>
        new(ErrorCodes.EmailAlreadyExists, message);

    public static Error NotFound(string message = "The requested resource was not found.") =>
        new(ErrorCodes.NotFound, message);

    public static Error Unauthorized(string message = "Authentication is required to access this resource.") =>
        new(ErrorCodes.Unauthorized, message);

    public static Error Internal(string message = "An unexpected server error occurred.") =>
        new(ErrorCodes.InternalError, message);
}
