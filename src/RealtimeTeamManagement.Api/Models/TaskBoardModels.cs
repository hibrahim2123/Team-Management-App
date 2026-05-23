namespace RealtimeTeamManagement.Api.Models;

public sealed record TaskBoardResponse(
    IReadOnlyList<BoardTaskDto> Tasks,
    DateTimeOffset LastUpdatedAt);

public sealed record BoardTaskDto(
    Guid Id,
    string Title,
    string Description,
    string Assignee,
    string Priority,
    TaskStatusColumn Status,
    DateOnly DueDate,
    DateTimeOffset UpdatedAt);

public sealed record CreateTaskRequest(
    string Title,
    string Description,
    string Assignee,
    string Priority,
    TaskStatusColumn Status,
    DateOnly DueDate);

public sealed record MoveTaskRequest(TaskStatusColumn Status);

public enum TaskStatusColumn
{
    Backlog,
    InProgress,
    Review,
    Done
}