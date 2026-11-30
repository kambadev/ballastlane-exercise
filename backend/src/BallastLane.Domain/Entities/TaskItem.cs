namespace BallastLane.Domain.Entities;

public sealed class TaskItem
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TaskItemStatus Status { get; set; }
    public DateOnly DueDate { get; set; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime UpdatedAtUtc { get; set; }
}
