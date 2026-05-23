using RealtimeTeamManagement.Api.Models;

namespace RealtimeTeamManagement.Api.Services;

public sealed class TaskBoardService
{
    private readonly Lock _lock = new();
    private readonly List<BoardTask> _tasks;
    private DateTimeOffset _lastUpdatedAt;

    public TaskBoardService()
    {
        _tasks =
        [
            new BoardTask(
                Guid.NewGuid(),
                "Sprint hedeflerini netlestir",
                "Haftalik planlama icin teknik ve urun bagimliliklarini cikar.",
                "Zeynep",
                "High",
                TaskStatusColumn.Backlog,
                DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
                DateTimeOffset.UtcNow),
            new BoardTask(
                Guid.NewGuid(),
                "SignalR baglanti akislarini kur",
                "Hub event adlarini ve reconnect stratejisini ilk surumde sabitle.",
                "Emre",
                "Critical",
                TaskStatusColumn.InProgress,
                DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
                DateTimeOffset.UtcNow),
            new BoardTask(
                Guid.NewGuid(),
                "Task board UI tasarla",
                "Kolon duzeni ve kart detaylarini mobil uyumlu olacak sekilde cikar.",
                "Elif",
                "Medium",
                TaskStatusColumn.Review,
                DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3)),
                DateTimeOffset.UtcNow),
            new BoardTask(
                Guid.NewGuid(),
                "API iskeletini olustur",
                "Temel endpointler ve OpenAPI dokumani hazir olsun.",
                "Can",
                "Low",
                TaskStatusColumn.Done,
                DateOnly.FromDateTime(DateTime.UtcNow),
                DateTimeOffset.UtcNow)
        ];

        _lastUpdatedAt = DateTimeOffset.UtcNow;
    }

    public TaskBoardResponse GetBoard()
    {
        lock (_lock)
        {
            return new TaskBoardResponse(
                _tasks
                    .OrderBy(task => task.Status)
                    .ThenBy(task => task.DueDate)
                    .Select(Map)
                    .ToArray(),
                _lastUpdatedAt);
        }
    }

    public BoardTaskDto AddTask(CreateTaskRequest request)
    {
        var task = new BoardTask(
            Guid.NewGuid(),
            request.Title.Trim(),
            request.Description.Trim(),
            request.Assignee.Trim(),
            request.Priority.Trim(),
            request.Status,
            request.DueDate,
            DateTimeOffset.UtcNow);

        lock (_lock)
        {
            _tasks.Add(task);
            _lastUpdatedAt = DateTimeOffset.UtcNow;

            return Map(task);
        }
    }

    public BoardTaskDto? MoveTask(Guid taskId, MoveTaskRequest request)
    {
        lock (_lock)
        {
            var index = _tasks.FindIndex(task => task.Id == taskId);

            if (index < 0)
            {
                return null;
            }

            var updatedTask = _tasks[index] with
            {
                Status = request.Status,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            _tasks[index] = updatedTask;
            _lastUpdatedAt = DateTimeOffset.UtcNow;

            return Map(updatedTask);
        }
    }

    private static BoardTaskDto Map(BoardTask task)
    {
        return new BoardTaskDto(
            task.Id,
            task.Title,
            task.Description,
            task.Assignee,
            task.Priority,
            task.Status,
            task.DueDate,
            task.UpdatedAt);
    }

    private sealed record BoardTask(
        Guid Id,
        string Title,
        string Description,
        string Assignee,
        string Priority,
        TaskStatusColumn Status,
        DateOnly DueDate,
        DateTimeOffset UpdatedAt);
}