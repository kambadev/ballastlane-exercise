using System.Globalization;
using BallastLane.Application.DTOs;
using BallastLane.Domain.Common;
using BallastLane.Domain.Entities;

namespace BallastLane.Application.Validation;

public sealed record ValidatedTaskInput(
    string Title,
    string Description,
    TaskItemStatus Status,
    DateOnly DueDate);

public static class TaskValidator
{
    public static bool TryParseExactStatus(string? status, out TaskItemStatus parsed)
    {
        switch (status)
        {
            case "Todo":
                parsed = TaskItemStatus.Todo;
                return true;
            case "InProgress":
                parsed = TaskItemStatus.InProgress;
                return true;
            case "Done":
                parsed = TaskItemStatus.Done;
                return true;
            default:
                parsed = default;
                return false;
        }
    }

    public static Result<TaskItemStatus?> ValidateOptionalStatusFilter(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return Result<TaskItemStatus?>.Success(null);
        }

        if (!TryParseExactStatus(status, out var parsed))
        {
            return Result<TaskItemStatus?>.Failure(
                Error.Validation(new Dictionary<string, string[]>
                {
                    ["status"] = ["Status must be one of: Todo, InProgress, Done."]
                }));
        }

        return Result<TaskItemStatus?>.Success(parsed);
    }

    public static Result<ValidatedTaskInput> ValidateSaveTask(SaveTaskRequestDto? request)
    {
        if (request is null)
        {
            return Result<ValidatedTaskInput>.Failure(
                Error.Validation(new Dictionary<string, string[]>
                {
                    ["body"] = ["Request body is required."]
                }));
        }

        var errors = new Dictionary<string, string[]>();

        var trimmedTitle = request.Title?.Trim() ?? string.Empty;
        if (trimmedTitle.Length is < 1 or > 150)
        {
            errors["title"] = ["Title is required and must not exceed 150 characters."];
        }

        var description = (request.Description ?? string.Empty).Trim();
        if (description.Length > 1000)
        {
            errors["description"] = ["Description must not exceed 1000 characters."];
        }

        if (!TryParseExactStatus(request.Status, out var parsedStatus))
        {
            errors["status"] = ["Status must be one of: Todo, InProgress, Done."];
        }

        DateOnly parsedDueDate = default;
        if (string.IsNullOrWhiteSpace(request.DueDate) ||
            !DateOnly.TryParseExact(
                request.DueDate.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out parsedDueDate))
        {
            errors["dueDate"] = ["Due date is required and must be a valid YYYY-MM-DD date."];
        }

        if (errors.Count > 0)
        {
            return Result<ValidatedTaskInput>.Failure(Error.Validation(errors));
        }

        return Result<ValidatedTaskInput>.Success(
            new ValidatedTaskInput(trimmedTitle, description, parsedStatus, parsedDueDate));
    }
}
