using CMDocumentRepository.Domain.Enums;
using System.Text.Json.Serialization;

namespace CMDocumentRepository.Application.DTOs;

public record TaskDto
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public TaskPriority Priority { get; init; }
    public AppTaskStatus Status { get; init; }
    public Guid? AssigneeId { get; init; }
    public string? AssigneeName { get; init; }
    public Guid CreatedBy { get; init; }
    public string CreatorName { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime? DueDate { get; init; }
    public int OrderNumber { get; init; }
    /// <summary>Связанный документ (для задач на согласование)</summary>
    public Guid? DocumentId { get; init; }
}

public record CreateTaskDto
{
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public TaskPriority Priority { get; init; } = TaskPriority.Medium;
    public Guid? AssigneeId { get; init; }
    public DateTime? DueDate { get; init; }
}

public record UpdateTaskDto
{
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public TaskPriority Priority { get; init; }
    public AppTaskStatus Status { get; init; }
    public Guid? AssigneeId { get; init; }
    public DateTime? DueDate { get; init; }
}

public record MoveTaskDto
{
    public Guid TaskId { get; init; }
    public int NewOrder { get; init; }
    // Приходит строкой из JS ("Backlog"/"InProgress"/...) — нужен строковый конвертер enum
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public AppTaskStatus NewStatus { get; init; }
}
